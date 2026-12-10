using Logic.Serialization;
using Refit;

namespace Logic.Interfaces;

public interface IAutoDevApi
{
    [Get("/listings")]
    Task<VehicleListingEnvelope> SearchListingsAsync(
        [Query] AutoDevListingQuery query,
        [Authorize("Bearer")] string apiKey,
        CancellationToken cancellationToken);
}

public sealed record AutoDevListingQuery(
    [property: AliasAs("vehicle.make")] string Make,
    [property: AliasAs("vehicle.model")] string Model,
    [property: AliasAs("vehicle.year")] int Year)
{
    [AliasAs("limit")]
    public int Limit { get; init; } = 1;

    [AliasAs("sort")]
    public string Sort { get; init; } = "updatedAt.desc";
}
