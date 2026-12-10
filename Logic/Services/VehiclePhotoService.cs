using System.Security.Cryptography;
using System.Text;
using Logic.Interfaces;
using Microsoft.Extensions.Configuration;
using Refit;
using Shared;

namespace Logic.Services;

public sealed class VehiclePhotoService(
    HttpClient httpClient,
    IAutoDevApi autoDev,
    ICarImagesApi carImages,
    IGlobalConfigService globalConfig,
    DiskContentCache diskCache,
    IConfiguration configuration) : IVehiclePhotoService
{
    private const int MaximumCachedPhotos = 100;
    private static readonly IReadOnlyDictionary<string, string> PhotoExtensions =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = ImageMediaTypes.Jpeg,
            [".png"] = ImageMediaTypes.Png,
            [".webp"] = ImageMediaTypes.Webp,
            [".gif"] = ImageMediaTypes.Gif
        };

    public async Task<VehiclePhotoContent?> GetPhotoAsync(
        string make, string model, int year, CancellationToken cancellationToken)
    {
        var config = await globalConfig.GetAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(config.CarImagesApiKey) &&
            string.IsNullOrWhiteSpace(config.AutoDevApiKey))
        {
            return null;
        }

        var cachePath = configuration["PHOTO_CACHE_PATH"];
        if (string.IsNullOrWhiteSpace(cachePath))
        {
            cachePath = Path.Combine(AppContext.BaseDirectory, "data", "vehicle-photos");
        }
        Directory.CreateDirectory(cachePath);

        var cacheKeys = new List<(string Provider, string Key)>(2);
        if (!string.IsNullOrWhiteSpace(config.CarImagesApiKey))
        {
            cacheKeys.Add(("car-images", CreateCacheKey("car-images", make, model, year)));
        }
        if (!string.IsNullOrWhiteSpace(config.AutoDevApiKey))
        {
            cacheKeys.Add(("auto-dev", CreateCacheKey("auto-dev", make, model, year)));
        }

        foreach (var cacheKey in cacheKeys)
        {
            var cachedPhoto = diskCache.TryOpen(cachePath, cacheKey.Key, PhotoExtensions);
            if (cachedPhoto is not null)
            {
                return new(File.OpenRead(cachedPhoto.Path), cachedPhoto.ContentType);
            }
        }

        ProviderPhotoResponse? providerPhoto = null;

        if (!string.IsNullOrWhiteSpace(config.CarImagesApiKey))
        {
            providerPhoto = await TryCarImagesAsync(
                make, model, year, config.CarImagesApiKey, cancellationToken);
        }

        if (providerPhoto is null &&
            !string.IsNullOrWhiteSpace(config.AutoDevApiKey))
        {
            providerPhoto = await TryAutoDevAsync(
                make, model, year, config.AutoDevApiKey, cancellationToken);
        }

        if (providerPhoto is null)
        {
            return null;
        }
        using (providerPhoto.Response)
        {
            var contentType = providerPhoto.Response.Content.Headers.ContentType?.MediaType;
            if (contentType is not (
                ImageMediaTypes.Jpeg or
                ImageMediaTypes.Png or
                ImageMediaTypes.Webp or
                ImageMediaTypes.Gif))
            {
                throw new InvalidDataException(
                    "The vehicle photo provider returned an unsupported image.");
            }

            var key = CreateCacheKey(providerPhoto.Provider, make, model, year);
            await using var content = await providerPhoto.Response.Content.ReadAsStreamAsync(cancellationToken);
            var stored = await diskCache.StoreAsync(
                cachePath,
                key,
                contentType,
                content,
                PhotoExtensions,
                MaximumCachedPhotos,
                cancellationToken);
            return new(File.OpenRead(stored.Path), stored.ContentType);
        }
    }

    private async Task<ProviderPhotoResponse?> TryCarImagesAsync(
        string make,
        string model,
        int year,
        string apiKey,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await carImages.GetImageAsync(
                make.Trim(), model.Trim(), year, "front34", 800, "webp",
                apiKey.Trim(), cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return new ProviderPhotoResponse(response, "car-images");
            }
            response.Dispose();
            return null;
        }
        catch (ApiException)
        {
            return null;
        }
    }

    private async Task<ProviderPhotoResponse?> TryAutoDevAsync(
        string make,
        string model,
        int year,
        string apiKey,
        CancellationToken cancellationToken)
    {
        var payload = await autoDev.SearchListingsAsync(
            new AutoDevListingQuery(make.Trim(), model.Trim(), year),
            apiKey.Trim(),
            cancellationToken);
        var photoUrl = payload?.Data
            .Select(item => item.RetailListing?.PrimaryImage)
            .FirstOrDefault(url => Uri.TryCreate(
                url,
                UriKind.Absolute,
                out var uri) &&
                uri.Scheme is "https" or "http");
        if (photoUrl is null)
        {
            return null;
        }

        var response = await httpClient.GetAsync(
            photoUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return new ProviderPhotoResponse(response, "auto-dev");
        }
        response.Dispose();
        return null;
    }

    private sealed record ProviderPhotoResponse(HttpResponseMessage Response, string Provider);

    private static string CreateCacheKey(
        string provider,
        string make,
        string model,
        int year) =>
        Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(
                $"{provider.Trim().ToUpperInvariant()}\n" +
                $"{year}\n" +
                $"{make.Trim().ToUpperInvariant()}\n" +
                $"{model.Trim().ToUpperInvariant()}")));
}
