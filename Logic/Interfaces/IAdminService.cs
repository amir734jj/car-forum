using Shared;

namespace Logic.Interfaces;

public interface IAdminService
{
    Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(
        CancellationToken cancellationToken);
    Task<bool> UpdateRoleAsync(
        Guid userId, bool isAdmin, CancellationToken cancellationToken);
}
