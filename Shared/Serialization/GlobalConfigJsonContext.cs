using System.Text.Json.Serialization;

namespace Shared.Serialization;

[JsonSourceGenerationOptions(
    NumberHandling = JsonNumberHandling.AllowReadingFromString)]
[JsonSerializable(typeof(GlobalConfig))]
[JsonSerializable(typeof(Dictionary<string, string>))]
public sealed partial class GlobalConfigJsonContext : JsonSerializerContext;
