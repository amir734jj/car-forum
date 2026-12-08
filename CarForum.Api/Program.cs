using CarForum.Api;
using System.Text.Json;
using Refit;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, VehicleJsonContext.Default));
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient("Nhtsa", client =>
{
    client.BaseAddress = new Uri("https://vpic.nhtsa.dot.gov/api/vehicles/");
    client.Timeout = TimeSpan.FromSeconds(15);
}).AddTypedClient<INhtsaApi>((client, _) => RestService.ForGenerated<INhtsaApi>(client, VehicleJsonContext.Default));
builder.Services.AddTransient<NhtsaClient>();

var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
    {
        app.Logger.LogWarning("NHTSA vehicle catalog request timed out.");
        await Results.Problem("The vehicle catalog timed out. Please try again.",
            statusCode: StatusCodes.Status504GatewayTimeout).ExecuteAsync(context);
    }
    catch (Exception ex) when (ex is HttpRequestException or ApiExceptionBase or JsonException or InvalidDataException)
    {
        app.Logger.LogError(ex, "NHTSA vehicle catalog request failed.");
        await Results.Problem("The vehicle catalog is currently unavailable. Please try again.",
            statusCode: StatusCodes.Status502BadGateway).ExecuteAsync(context);
    }
});

app.MapGet("/api/makes", async (string? search, NhtsaClient catalog, CancellationToken cancellationToken) =>
{
    if (search?.Length > 100)
        return Results.BadRequest("Search must be at most 100 characters.");

    var makes = await catalog.GetMakesAsync(cancellationToken);
    var term = search?.Trim();
    return Results.Ok(makes.Where(make => string.IsNullOrEmpty(term) ||
        make.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray());
});

app.MapGet("/api/cars", async (string? make, int? year, string? model,
    NhtsaClient catalog, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(make) || make.Length > 100)
        return Results.BadRequest("A make of at most 100 characters is required.");
    if (year is null or < 1900 or > 2100)
        return Results.BadRequest("A model year between 1900 and 2100 is required.");
    if (model?.Length > 100)
        return Results.BadRequest("Model must be at most 100 characters.");

    var makes = await catalog.GetMakesAsync(cancellationToken);
    var matchingMakes = makes.Where(item =>
        string.Equals(item.Name, make.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
    if (matchingMakes.Length == 0)
        return Results.NotFound("The make was not found in the vehicle catalog.");

    var cars = await catalog.GetCarsAsync(matchingMakes, year.Value, cancellationToken);
    var term = model?.Trim();
    return Results.Ok(cars.Where(car => string.IsNullOrEmpty(term) ||
        car.Model.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray());
});

app.Run();
