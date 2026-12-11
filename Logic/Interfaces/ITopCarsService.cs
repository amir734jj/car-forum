using Shared;

namespace Logic.Interfaces;

public interface ITopCarsService
{
    Task<IReadOnlyList<TopGarageCarResponse>> GetAsync(
        CancellationToken cancellationToken);
}
