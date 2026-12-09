using Data;
using Shared;

namespace Logic.Interfaces;

public interface IImageService
{
    bool IsConfigured { get; }
    Task<ImageResponse> UploadAsync(Guid ownerId, byte[] content, CancellationToken cancellationToken);
    Task<ImageContent?> OpenReadAsync(Guid id, CancellationToken cancellationToken);
    Task AttachAsync(DatabaseContext context, Guid ownerId, Guid postId, Guid? commentId,
        IReadOnlyCollection<Guid> imageIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<ImageResponse>> GetAsync(
        Guid postId, Guid? commentId, CancellationToken cancellationToken);
    Task ScheduleDeletionAsync(DatabaseContext context, Guid? postId, Guid? commentId,
        CancellationToken cancellationToken);
    Task CleanupAsync(CancellationToken cancellationToken);
}
