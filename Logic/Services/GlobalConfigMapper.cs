using System.Text.Json;
using Shared;
using Shared.Serialization;

namespace Logic.Services;

public static class GlobalConfigMapper
{
    public static IReadOnlyDictionary<string, string> ToEntries(GlobalConfig config) =>
        JsonSerializer
            .SerializeToElement(
                config,
                GlobalConfigJsonContext.Default.GlobalConfig)
            .EnumerateObject()
            .ToDictionary(
                property => property.Name,
                property => property.Value.ValueKind == JsonValueKind.String
                    ? property.Value.GetString() ?? ""
                    : property.Value.GetRawText(),
                StringComparer.Ordinal);

    public static GlobalConfig FromEntries(
        IEnumerable<KeyValuePair<string, string>> entries) =>
        JsonSerializer.Deserialize(
            JsonSerializer.SerializeToUtf8Bytes(
                entries.ToDictionary(entry => entry.Key, entry => entry.Value),
                GlobalConfigJsonContext.Default.DictionaryStringString),
            GlobalConfigJsonContext.Default.GlobalConfig)
        ?? new GlobalConfig();

    public static IReadOnlyDictionary<string, string> GetDefaultEntries() =>
        ToEntries(new GlobalConfig());
}
