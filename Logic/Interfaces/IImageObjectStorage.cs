namespace Logic.Interfaces;

public interface IImageObjectStorage
{
    bool IsConfigured { get; }
    Task UploadAsync(string key, Stream content, string contentType, CancellationToken cancellationToken);
    Task<ImageContent?> OpenReadAsync(string key, CancellationToken cancellationToken);
    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
