using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Shared;
using System.Runtime.CompilerServices;

namespace Logic.Services;

public sealed class S3ImageObjectStorage : IImageObjectStorage, IDisposable
{
    private const string BucketName = "car-forum";
    private readonly AmazonS3Client? _client;

    public bool IsConfigured => _client is not null;

    public S3ImageObjectStorage(
        IConfiguration configuration, ILogger<S3ImageObjectStorage> logger)
    {
        var endpoint = configuration["SPACES_ENDPOINT"];
        var key = configuration["SPACES_KEY"];
        var secret = configuration["SPACES_SECRET"];
        if (string.IsNullOrWhiteSpace(endpoint) ||
            string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(secret))
        {
            logger.LogWarning(
                "Image uploads are unavailable. Set SPACES_ENDPOINT, SPACES_KEY and SPACES_SECRET.");
            return;
        }

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
        {
            logger.LogError(
                "SPACES_ENDPOINT must be an HTTPS endpoint without credentials, query or fragment.");
            return;
        }

        var serviceUrl = new UriBuilder(uri) { Path = "", Query = "", Fragment = "" }.Uri;
        var signingRegion = configuration["SPACES_REGION"] ?? "auto";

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
        string key, Stream content, string contentType, Guid ownerId,
        CancellationToken cancellationToken)
    {
        try
        {
            var request = new PutObjectRequest
            {
                BucketName = BucketName,
                Key = key,
                InputStream = content,
                ContentType = contentType,
                AutoCloseStream = false,
                UseChunkEncoding = false,
                DisablePayloadSigning = true,
                Headers = { CacheControl = "private, max-age=3600" }
            };
            request.Metadata.Add("x-amz-meta-owner-id", ownerId.ToString("N"));
            await Client.PutObjectAsync(request, cancellationToken);
        }
        catch (AmazonS3Exception exception)
        {
            throw new ImageObjectStorageException(
                $"S3 upload failed with {exception.ErrorCode}.", exception);
        }
    }

    public async Task<ImageObjectMetadata?> GetMetadataAsync(
        string key, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new ImageObjectStorageException(
                "Image storage is not configured.",
                new InvalidOperationException("Check the S3 environment variables."));
        }

        GetObjectMetadataResponse response;
        try
        {
            response = await Client.GetObjectMetadataAsync(new GetObjectMetadataRequest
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
        catch (AmazonServiceException exception)
        {
            throw new ImageObjectStorageException(
                "S3 metadata lookup failed.", exception);
        }

        var metadataKey = response.Metadata.Keys.FirstOrDefault(
            name => string.Equals(name, "x-amz-meta-owner-id", StringComparison.OrdinalIgnoreCase));
        if (metadataKey is null)
        {
            return null;
        }

        var ownerValue = response.Metadata[metadataKey];
        if (!Guid.TryParseExact(ownerValue, "N", out var ownerId))
        {
            return null;
        }

        var lastModified = response.LastModified
            ?? throw new InvalidDataException("The image object has no last-modified timestamp.");
        return new(ownerId, new DateTimeOffset(lastModified.ToUniversalTime()));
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

    public async IAsyncEnumerable<ImageObjectInfo> ListImagesAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string? continuationToken = null;
        do
        {
            var response = await Client.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName = BucketName,
                Prefix = "car-forum/images/",
                ContinuationToken = continuationToken
            }, cancellationToken);
            foreach (var item in response.S3Objects ?? [])
            {
                if (string.IsNullOrWhiteSpace(item.Key))
                {
                    throw new InvalidDataException("S3 returned an image object without a key.");
                }

                yield return new ImageObjectInfo(
                    item.Key,
                    new DateTimeOffset((item.LastModified
                        ?? throw new InvalidDataException("The image object has no last-modified timestamp."))
                        .ToUniversalTime()));
            }
            if (response.IsTruncated == true && string.IsNullOrWhiteSpace(response.NextContinuationToken))
            {
                throw new InvalidDataException("S3 marked an image list as truncated without a continuation token.");
            }
            continuationToken = response.IsTruncated == true ? response.NextContinuationToken : null;
        }
        while (continuationToken is not null);
    }

    private AmazonS3Client Client => _client ??
        throw new InvalidOperationException(
            "Image storage is not configured. Check the SPACES environment variables.");

    public void Dispose() => _client?.Dispose();
}

public sealed class ImageObjectStorageException(string message, Exception innerException)
    : Exception(message, innerException);
