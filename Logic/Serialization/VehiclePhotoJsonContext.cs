using System.Text.Json;
using System.Text.Json.Serialization;

namespace Logic.Serialization;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(VehicleListingEnvelope))]
public sealed partial class VehiclePhotoJsonContext : JsonSerializerContext;

public sealed record VehicleListingEnvelope(VehicleListing[] Data);
public sealed record VehicleListing(VehicleListingRetail? RetailListing);
public sealed record VehicleListingRetail(string? PrimaryImage);
