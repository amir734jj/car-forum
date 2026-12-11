using Data;
using Models.Entities;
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

    Task<ImageContent?> OpenReadAsync(string key, CancellationToken cancellationToken);

    Task AttachAsync(
        DatabaseContext context, Guid ownerId, AttachmentType type, Guid targetId,
        IReadOnlyCollection<string> imageKeys,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ImageResponse>> GetAsync(
        AttachmentType type, Guid targetId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<ImageResponse>>> GetManyAsync(
        AttachmentType type,
        IReadOnlyCollection<Guid> targetIds,
        CancellationToken cancellationToken);

    Task DeleteAttachmentsAsync(
        DatabaseContext context, AttachmentType type, IReadOnlyCollection<Guid> targetIds,
        CancellationToken cancellationToken);

    Task CleanupAsync(CancellationToken cancellationToken);
}
