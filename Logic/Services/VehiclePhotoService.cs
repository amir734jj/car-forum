using System.Security.Cryptography;
using System.Text;
using Logic.Interfaces;
using Microsoft.Extensions.Configuration;
using Shared;

namespace Logic.Services;

public sealed class VehiclePhotoService(
    HttpClient httpClient,
    IAutoDevApi autoDev,
    IGlobalConfigService globalConfig,
    IConfiguration configuration) : IVehiclePhotoService
{
    private const int MaximumCachedPhotos = 100;
    private static readonly SemaphoreSlim CacheLock = new(1, 1);

    public async Task<VehiclePhotoContent?> GetPhotoAsync(
        string make, string model, int year, CancellationToken cancellationToken)
    {
        var config = await globalConfig.GetAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(config.AutoDevApiKey))
        {
            return null;
        }

        var cachePath = configuration["PHOTO_CACHE_PATH"];
        if (string.IsNullOrWhiteSpace(cachePath))
        {
            cachePath = Path.Combine(AppContext.BaseDirectory, "data", "vehicle-photos");
        }
        Directory.CreateDirectory(cachePath);

        var key = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"{year}\n{make.Trim()}\n{model.Trim()}")));
        var photoPath = Path.Combine(cachePath, $"{key}.photo");
        var typePath = Path.Combine(cachePath, $"{key}.type");
        if (File.Exists(photoPath) && File.Exists(typePath))
        {
            File.SetLastAccessTimeUtc(photoPath, DateTime.UtcNow);
            return new(File.OpenRead(photoPath), await File.ReadAllTextAsync(typePath, cancellationToken));
        }

        await CacheLock.WaitAsync(cancellationToken);
        try
        {
            if (File.Exists(photoPath) && File.Exists(typePath))
            {
                return new(File.OpenRead(photoPath), await File.ReadAllTextAsync(typePath, cancellationToken));
            }

            var photoUrl = await FindPhotoUrlAsync(
                make, model, year, config.AutoDevApiKey, cancellationToken);
            if (photoUrl is null)
            {
                return null;
            }

            using var photoResponse = await httpClient.GetAsync(photoUrl, cancellationToken);
            photoResponse.EnsureSuccessStatusCode();
            var contentType = photoResponse.Content.Headers.ContentType?.MediaType;
            if (contentType is not (
                ImageMediaTypes.Jpeg or
                ImageMediaTypes.Png or
                ImageMediaTypes.Webp or
                ImageMediaTypes.Gif))
            {
                throw new InvalidDataException("Auto.dev returned an unsupported image.");
            }

            var temporaryPath = $"{photoPath}.{Guid.NewGuid():N}.tmp";
            try
            {
                await using (var target = File.Create(temporaryPath))
                {
                    await photoResponse.Content.CopyToAsync(target, cancellationToken);
                }
                File.Move(temporaryPath, photoPath);
                await File.WriteAllTextAsync(typePath, contentType, cancellationToken);
                EnforceCacheEntryLimit(cachePath, cancellationToken);
                return new(File.OpenRead(photoPath), contentType);
            }
            catch
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
                if (File.Exists(photoPath))
                {
                    File.Delete(photoPath);
                }
                if (File.Exists(typePath))
                {
                    File.Delete(typePath);
                }
                throw;
            }
        }
        finally
        {
            CacheLock.Release();
        }
    }

    private async Task<string?> FindPhotoUrlAsync(
        string make, string model, int year, string apiKey, CancellationToken cancellationToken)
    {
        var payload = await autoDev.SearchListingsAsync(
            new AutoDevListingQuery(make.Trim(), model.Trim(), year),
            apiKey,
            cancellationToken);
        return payload?.Data
            .Select(item => item.RetailListing?.PrimaryImage)
            .FirstOrDefault(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                uri.Scheme is "https" or "http");
    }

    private static void EnforceCacheEntryLimit(string cachePath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var files = Directory.EnumerateFiles(cachePath, "*.photo")
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastAccessTimeUtc)
            .ToArray();
        foreach (var file in files.Skip(MaximumCachedPhotos))
        {
            var typePath = Path.ChangeExtension(file.FullName, ".type");
            file.Delete();
            if (File.Exists(typePath))
            {
                File.Delete(typePath);
            }
        }
    }
}
