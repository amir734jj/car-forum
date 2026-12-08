using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Logic.Services;

namespace Api;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(VpicResponse<MakeResult>))]
[JsonSerializable(typeof(VpicResponse<ModelResult>))]
[JsonSerializable(typeof(VehicleMake[]))]
[JsonSerializable(typeof(Car[]))]
[JsonSerializable(typeof(ProblemDetails))]
internal sealed partial class VehicleJsonContext : JsonSerializerContext;
