using Shared;
using Logic.Services;
using Logic.Interfaces;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

internal static class CatalogEndpoints
{
    private const string MissingVehiclePhotoUrl =
        "https://placehold.co/800x450.png?text=No+vehicle+photo";

    internal static void MapCatalogEndpoints(IEndpointRouteBuilder app)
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

        app.MapGet("/api/cars/quick-search", async Task<Results<
                Ok<CarSearchResponse[]>, BadRequest<string>>> (
            string query,
            NhtsaClient catalog,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(query) || query.Trim().Length > 120)
            {
                return TypedResults.BadRequest("Enter a make, model, and year using at most 120 characters.");
            }

            var tokens = query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var year = tokens.Select(token => int.TryParse(token, out var value) ? (int?)value : null)
                .LastOrDefault(value => value is not null) ?? DateTime.UtcNow.Year;

            var search = string.Join(' ', tokens.Where(token =>
                !int.TryParse(token, out var value) || value != year));
            var makes = await catalog.GetMakesAsync(cancellationToken);
            var makeMatches = makes.Where(item =>
                    search.StartsWith(item.Name, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(item => item.Name.Length)
                .Take(3)
                .ToArray();
            var results = new List<CarSearchResponse>();
            foreach (var make in makeMatches)
            {
                var model = search[make.Name.Length..].Trim();
                var cars = await catalog.GetCarsAsync([make], year, cancellationToken);
                results.AddRange(cars.Where(car => string.IsNullOrWhiteSpace(model) ||
                        car.Model.Contains(model, StringComparison.OrdinalIgnoreCase))
                    .Select(car => new CarSearchResponse(
                        car.MakeId, car.Make, car.ModelId, car.Model, car.Year)));
            }
            return TypedResults.Ok(results.Take(20).ToArray());
        }).AllowAnonymous().WithTags("Catalog").WithSummary("Quick-search a car with natural text");

        app.MapGet("/api/car-photos", async Task<Results<
                PushStreamHttpResult, RedirectHttpResult>> (
            HttpContext context,
            string make,
            string model,
            int year,
            IVehiclePhotoService photos,
            CancellationToken cancellationToken) =>
        {
            var photo = await photos.GetPhotoAsync(make, model, year, cancellationToken);
            if (photo is null)
            {
                return TypedResults.Redirect(MissingVehiclePhotoUrl);
            }

            context.Response.Headers.CacheControl = "public, max-age=86400";
            return TypedResults.Stream(async output =>
            {
                using (photo)
                {
                    await photo.Content.CopyToAsync(output, cancellationToken);
                }
            }, photo.ContentType);
        }).AllowAnonymous().WithTags("Catalog").WithSummary("Get and cache a vehicle photo");
    }
}
