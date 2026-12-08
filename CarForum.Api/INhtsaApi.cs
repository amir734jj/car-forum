using System.Text.Json.Serialization;
using Refit;

namespace CarForum.Api;

public interface INhtsaApi
{
    [Get("/GetMakesForVehicleType/{type}?format=json")]
    Task<VpicResponse<MakeResult>> GetMakesAsync(string type, CancellationToken cancellationToken);

    [Get("/GetModelsForMakeIdYear/makeId/{makeId}/modelyear/{year}/vehicleType/{type}?format=json")]
    Task<VpicResponse<ModelResult>> GetModelsAsync(
        int makeId, int year, string type, CancellationToken cancellationToken);
}

public sealed record VpicResponse<T>(
    [property: JsonRequired] T[]? Results);

public sealed record MakeResult(
    [property: JsonRequired] int MakeId,
    [property: JsonRequired] string? MakeName);

public sealed record ModelResult(
    [property: JsonPropertyName("Make_ID"), JsonRequired] int MakeId,
    [property: JsonPropertyName("Make_Name"), JsonRequired] string? MakeName,
    [property: JsonPropertyName("Model_ID"), JsonRequired] int ModelId,
    [property: JsonPropertyName("Model_Name"), JsonRequired] string? ModelName);
