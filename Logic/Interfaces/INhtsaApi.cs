using Refit;
using System.Text.Json.Serialization;

namespace Logic.Interfaces;

public interface INhtsaApi
{
    [Get("/GetMakesForVehicleType/{type}?format=json")]
    Task<VpicResponse<MakeResult>> GetMakesAsync(string type, CancellationToken cancellationToken);

    [Get("/GetModelsForMakeIdYear/makeId/{makeId}/modelyear/{year}/vehicleType/{type}?format=json")]
    Task<VpicResponse<ModelResult>> GetModelsAsync(
        int makeId, int year, string type, CancellationToken cancellationToken);
}

public sealed record VpicResponse<T>(T[]? Results);
public sealed record MakeResult(int MakeId, string? MakeName);
public sealed record ModelResult(
    [property: JsonPropertyName("Make_ID")] int MakeId,
    [property: JsonPropertyName("Make_Name")] string? MakeName,
    [property: JsonPropertyName("Model_ID")] int ModelId,
    [property: JsonPropertyName("Model_Name")] string? ModelName);
