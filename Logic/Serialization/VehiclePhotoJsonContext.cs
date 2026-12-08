using System.Text.Json;
using System.Text.Json.Serialization;

namespace Logic.Serialization;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(VehiclePhotoEnvelope))]
public sealed partial class VehiclePhotoJsonContext : JsonSerializerContext;

public sealed record VehiclePhotoEnvelope(VehiclePhotoData Data, string? RemovedAt);
public sealed record VehiclePhotoData(string[]? Retail);
