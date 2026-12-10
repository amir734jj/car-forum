using Shared;

namespace Logic.Interfaces;

public interface IUserProfileService
{
    Task<UserProfileResponse?> GetAsync(
        Guid userId, Guid? currentUserId, CancellationToken cancellationToken);

    Task<UserProfileResponse?> UpdateAsync(
        Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken);

    Task<string?> GetGravatarHashAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TopGarageCarResponse>> GetTopGarageCarsAsync(
        CancellationToken cancellationToken);

    Task<GarageCarResponse?> AddGarageCarAsync(
        Guid userId, AddGarageCarRequest request, CancellationToken cancellationToken);

    Task<bool> DeleteGarageCarAsync(
        Guid userId, Guid carId, CancellationToken cancellationToken);
}
