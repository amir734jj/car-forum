using Logic.DependencyInjection;
using Microsoft.Extensions.Caching.Memory;

namespace Logic.Services;

public record VehicleMake(int Id, string Name);
public record Car(int MakeId, string Make, int ModelId, string Model, int Year);

public sealed class NhtsaClient(INhtsaApi api, IMemoryCache cache) : IApplicationTransient
{
    private static readonly string[] VehicleTypes = ["car", "multipurpose passenger vehicle", "truck"];

    public async Task<VehicleMake[]> GetMakesAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue("makes", out VehicleMake[]? cached) && cached is not null)
        {
            return cached;
        }

        var responses = await Task.WhenAll(VehicleTypes.Select(type =>
            api.GetMakesAsync(type, cancellationToken)));
        var makes = responses.SelectMany(response =>
                response?.Results ?? throw new InvalidDataException("NHTSA returned an invalid response."))
            .Select(item => new VehicleMake(item.MakeId, RequiredName(item.MakeName)))
            .DistinctBy(item => item.Id)
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Id)
            .ToArray();

        cache.Set("makes", makes, TimeSpan.FromHours(6));
        return makes;
    }

    public async Task<Car[]> GetCarsAsync(VehicleMake[] makes, int year, CancellationToken cancellationToken)
    {
        var results = await Task.WhenAll(makes.Select(make => GetCarsForMakeAsync(make, year, cancellationToken)));
        return results.SelectMany(items => items)
            .DistinctBy(car => (car.MakeId, car.ModelId))
            .OrderBy(car => car.Model, StringComparer.OrdinalIgnoreCase)
            .ThenBy(car => car.MakeId)
            .ThenBy(car => car.ModelId)
            .ToArray();
    }

    private async Task<Car[]> GetCarsForMakeAsync(VehicleMake make, int year, CancellationToken cancellationToken)
    {
        var cacheKey = $"cars:{make.Id}:{year}";
        if (cache.TryGetValue(cacheKey, out Car[]? cached) && cached is not null)
        {
            return cached;
        }

        var responses = await Task.WhenAll(VehicleTypes.Select(type =>
            api.GetModelsAsync(make.Id, year, type, cancellationToken)));
        var cars = responses.SelectMany(response =>
                response?.Results ?? throw new InvalidDataException("NHTSA returned an invalid response."))
            .Select(item => new Car(item.MakeId, RequiredName(item.MakeName),
                item.ModelId, RequiredName(item.ModelName), year))
            .DistinctBy(car => (car.MakeId, car.ModelId))
            .ToArray();

        cache.Set(cacheKey, cars, TimeSpan.FromHours(1));
        return cars;
    }

    private static string RequiredName(string? name) =>
        !string.IsNullOrWhiteSpace(name) ? name : throw new InvalidDataException("NHTSA returned an invalid name.");
}
