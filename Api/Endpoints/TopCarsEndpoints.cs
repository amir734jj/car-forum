using Microsoft.AspNetCore.Http.HttpResults;
using Shared;

namespace Api.Endpoints;

internal static class TopCarsEndpoints
{
    internal static void MapTopCarsEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/top-cars", async Task<Ok<IReadOnlyList<TopGarageCarResponse>>> (
                ITopCarsService topCars,
                CancellationToken cancellationToken) =>
                TypedResults.Ok(await topCars.GetAsync(cancellationToken)))
            .AllowAnonymous()
            .WithTags("Top cars")
            .WithSummary("Get the most popular cars in member garages");
    }
}
