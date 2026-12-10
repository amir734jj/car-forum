namespace Logic.Interfaces;

public interface IImageObjectStorage
{
    bool IsConfigured { get; }

    Task UploadAsync(
        string key, Stream content, string contentType, Guid ownerId, CancellationToken cancellationToken);

    Task<ImageObjectMetadata?> GetMetadataAsync(string key, CancellationToken cancellationToken);

    Task<ImageContent?> OpenReadAsync(string key, CancellationToken cancellationToken);

    IAsyncEnumerable<ImageObjectInfo> ListImagesAsync(CancellationToken cancellationToken);

    Task DeleteAsync(string key, CancellationToken cancellationToken);
}

public sealed record ImageObjectMetadata(Guid OwnerId, DateTimeOffset UploadedAt);

public sealed record ImageObjectInfo(string Key, DateTimeOffset LastModified);
