using Shared;
using Logic.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/makes", async Task<Results<
                Ok<VehicleMakeResponse[]>, BadRequest<string>>> (
            string? search,
            NhtsaClient catalog,
            CancellationToken cancellationToken) =>
        {
            if (search?.Length > 100)
            {
                return TypedResults.BadRequest("Search must be at most 100 characters.");
            }

            var term = search?.Trim();
            var makes = (await catalog.GetMakesAsync(cancellationToken))
                .Where(make => string.IsNullOrEmpty(term) ||
                    make.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
                .Select(make => new VehicleMakeResponse(make.Id, make.Name))
                .ToArray();
            return TypedResults.Ok(makes);
        }).AllowAnonymous().WithTags("Catalog").WithSummary("Search vehicle makes");

        app.MapGet("/api/cars", async Task<Results<
                Ok<CarSearchResponse[]>, BadRequest<string>, NotFound<string>>> (
            string? make,
            int? year,
            string? model,
            NhtsaClient catalog,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(make) || make.Length > 100)
            {
                return TypedResults.BadRequest("A make of at most 100 characters is required.");
            }

            var maximumYear = VehicleYearLimits.Maximum;
            if (year is not { } requestedYear ||
                requestedYear < VehicleYearLimits.Minimum ||
                requestedYear > maximumYear)
            {
                return TypedResults.BadRequest(
                    $"A model year between {VehicleYearLimits.Minimum} and {maximumYear} is required.");
            }

            if (model?.Length > 100)
            {
                return TypedResults.BadRequest("Model must be at most 100 characters.");
            }

            var makes = await catalog.GetMakesAsync(cancellationToken);
            var matchingMakes = makes.Where(item =>
                string.Equals(item.Name, make.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matchingMakes.Length == 0)
            {
                return TypedResults.NotFound("The make was not found in the vehicle catalog.");
            }

            var term = model?.Trim();
            var cars = (await catalog.GetCarsAsync(
                    matchingMakes, requestedYear, cancellationToken))
                .Where(car => string.IsNullOrEmpty(term) ||
                    string.Equals(car.Model, term, StringComparison.OrdinalIgnoreCase))
                .Select(car => new CarSearchResponse(
                    car.MakeId, car.Make, car.ModelId, car.Model, car.Year))
                .ToArray();
            return TypedResults.Ok(cars);
        }).AllowAnonymous().WithTags("Catalog").WithSummary("Search cars by make, model, and year")
            .WithDescription("The optional model filter matches a complete model name, ignoring case and surrounding whitespace. Omit it to list all models for the make and year.");
    }
}
