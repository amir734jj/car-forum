using Shared;

namespace Logic.Interfaces;

public interface IAdminService
{
    Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(
        CancellationToken cancellationToken);
    Task<bool> UpdateRoleAsync(
        Guid actorId, Guid userId, bool isAdmin, CancellationToken cancellationToken);
    Task<bool> DeletePostAsync(Guid postId, CancellationToken cancellationToken);
    Task<bool> DeleteCommentAsync(Guid commentId, CancellationToken cancellationToken);
}
