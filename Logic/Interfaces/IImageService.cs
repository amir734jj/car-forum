using Data;
using Shared;

namespace Logic.Interfaces;

public interface IImageService
{
    bool IsConfigured { get; }
    Task<ImageResponse> UploadAsync(Guid ownerId, byte[] content, CancellationToken cancellationToken);
    Task UploadAvatarAsync(Guid ownerId, byte[] content, CancellationToken cancellationToken);
    Task<ImageContent?> OpenAvatarAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> DeleteAvatarAsync(Guid ownerId, CancellationToken cancellationToken);
    Task UploadGaragePhotoAsync(
        Guid ownerId, Guid carId, byte[] content, CancellationToken cancellationToken);
    Task<ImageContent?> OpenGaragePhotoAsync(Guid carId, CancellationToken cancellationToken);
    Task<bool> DeleteGaragePhotoAsync(
        Guid ownerId, Guid carId, CancellationToken cancellationToken);
    Task<ImageContent?> OpenReadAsync(Guid id, CancellationToken cancellationToken);
    Task AttachAsync(DatabaseContext context, Guid ownerId, Guid postId, Guid? commentId,
        IReadOnlyCollection<Guid> imageIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<ImageResponse>> GetAsync(
        Guid postId, Guid? commentId, CancellationToken cancellationToken);
    Task ScheduleDeletionAsync(DatabaseContext context, Guid? postId, Guid? commentId,
        CancellationToken cancellationToken);
    Task CleanupAsync(CancellationToken cancellationToken);
}
