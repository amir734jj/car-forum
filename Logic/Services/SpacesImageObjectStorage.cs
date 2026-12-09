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
    private readonly AmazonS3Client? _client;
    private readonly string? _bucket;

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

        var bucket = uri.AbsolutePath.Trim('/');
        var serviceUrl = new UriBuilder(uri) { Path = "", Query = "", Fragment = "" }.Uri;
        if (bucket.Length == 0 && uri.Host.EndsWith(".digitaloceanspaces.com", StringComparison.OrdinalIgnoreCase))
        {
            var parts = uri.Host[..^".digitaloceanspaces.com".Length].Split('.');
            if (parts.Length >= 2 && parts[^1] != "cdn")
            {
                bucket = string.Join(".", parts[..^1]);
                serviceUrl = new Uri($"https://{parts[^1]}.digitaloceanspaces.com");
            }
        }

        if (bucket.Length is < 3 or > 63 ||
            !char.IsAsciiLetterOrDigit(bucket[0]) || !char.IsAsciiLetterOrDigit(bucket[^1]) ||
            bucket.Any(character => !char.IsAsciiLetterLower(character) &&
                !char.IsAsciiDigit(character) && character is not '-' and not '.'))
        {
            logger.LogError("SPACES_ENDPOINT must include the bucket: https://bucket.region.digitaloceanspaces.com or https://region.digitaloceanspaces.com/bucket.");
            return;
        }

        _bucket = bucket;
        _client = new AmazonS3Client(key, secret, new AmazonS3Config
        {
            ServiceURL = serviceUrl.AbsoluteUri,
            AuthenticationRegion = "us-east-1",
            ForcePathStyle = true,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        });
    }

    public async Task UploadAsync(
        string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        await Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            AutoCloseStream = false,
            UseChunkEncoding = false,
            DisablePayloadSigning = true,
            Headers = { CacheControl = "private, max-age=3600" }
        }, cancellationToken);
    }

    public async Task<ImageContent?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        GetObjectResponse response;
        try
        {
            response = await Client.GetObjectAsync(new GetObjectRequest
            {
                BucketName = _bucket,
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
            BucketName = _bucket,
            Key = key
        }, cancellationToken);
    }

    private AmazonS3Client Client => _client ??
        throw new InvalidOperationException("Image storage is not configured. Check the SPACES environment variables.");

    public void Dispose() => _client?.Dispose();
}
