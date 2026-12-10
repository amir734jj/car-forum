using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Logic.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Shared;

namespace Logic.Services;

public sealed class SpacesImageObjectStorage : IImageObjectStorage, IDisposable
{
    private const string BucketName = "car-forum";
    private readonly AmazonS3Client? _client;

    public bool IsConfigured => _client is not null;

    public SpacesImageObjectStorage(
        IConfiguration configuration, ILogger<SpacesImageObjectStorage> logger)
    {
        var endpoint = configuration["SPACES_ENDPOINT"];
        var key = configuration["SPACES_KEY"];
        var secret = configuration["SPACES_SECRET"];
        if (string.IsNullOrWhiteSpace(endpoint) ||
            string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(secret))
        {
            logger.LogWarning("Image uploads are unavailable. Set SPACES_ENDPOINT, SPACES_KEY and SPACES_SECRET.");
            return;
        }

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
        {
            logger.LogError("SPACES_ENDPOINT must be an HTTPS bucket URL without credentials, query or fragment.");
            return;
        }

        var serviceUrl = new UriBuilder(uri) { Path = "", Query = "", Fragment = "" }.Uri;
        var signingRegion = configuration["SPACES_REGION"] ?? "auto";
        if (uri.Host.EndsWith(".digitaloceanspaces.com", StringComparison.OrdinalIgnoreCase))
        {
            var parts = uri.Host[..^".digitaloceanspaces.com".Length].Split('.');
            if (parts.Length > 0)
            {
                signingRegion = parts[^1];
                serviceUrl = new Uri($"https://{signingRegion}.digitaloceanspaces.com");
            }
        }

        _client = new AmazonS3Client(key, secret, new AmazonS3Config
        {
            ServiceURL = serviceUrl.AbsoluteUri,
            AuthenticationRegion = signingRegion,
            ForcePathStyle = true,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        });
    }

    public async Task UploadAsync(
        string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        try
        {
            await Client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = BucketName,
                Key = key,
                InputStream = content,
                ContentType = contentType,
                AutoCloseStream = false,
                UseChunkEncoding = false,
                DisablePayloadSigning = true,
                Headers = { CacheControl = "private, max-age=3600" }
            }, cancellationToken);
        }
        catch (AmazonS3Exception exception)
        {
            throw new ImageObjectStorageException(
                $"S3 upload failed with {exception.ErrorCode}.", exception);
        }
    }

    public async Task<ImageContent?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        GetObjectResponse response;
        try
        {
            response = await Client.GetObjectAsync(new GetObjectRequest
            {
                BucketName = BucketName,
                Key = key
            }, cancellationToken);
        }
        catch (AmazonS3Exception exception) when (
            exception.StatusCode == System.Net.HttpStatusCode.NotFound &&
            exception.ErrorCode is "NoSuchKey" or "NotFound")
        {
            return null;
        }

        var contentType = response.Headers.ContentType;
        if (string.IsNullOrWhiteSpace(contentType) ||
            !ImageUploadLimits.AcceptedTypes.Split(',').Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            response.Dispose();
            throw new InvalidDataException("The stored object does not have a supported image content type.");
        }

        return new(response.ResponseStream, contentType, response);
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        await Client.DeleteObjectAsync(new DeleteObjectRequest
        {
            BucketName = BucketName,
            Key = key
        }, cancellationToken);
    }

    private AmazonS3Client Client => _client ??
        throw new InvalidOperationException("Image storage is not configured. Check the SPACES environment variables.");

    public void Dispose() => _client?.Dispose();
}

public sealed class ImageObjectStorageException(string message, Exception innerException)
    : Exception(message, innerException);
