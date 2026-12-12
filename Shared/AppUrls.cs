using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;

namespace Shared;

public static class AppUrls
{
    public static string Attachment(string key) =>
        WithQuery("/api/attachments", ("key", key));

    public static string Gravatar(string hash) =>
        WithQuery(
            string.Concat("https://gravatar.com/avatar/", hash),
            ("d", "identicon"),
            ("s", "256"));

    public static string GaragePhoto(Guid id, string version) =>
        WithQuery(
            string.Concat("/api/users/garage/", id, "/photo"),
            ("v", version));

    public static string UserAvatar(Guid id, string? version = null) =>
        WithQuery(
            string.Concat("/api/users/", id, "/avatar"),
            ("v", version));

    public static string VehicleDiscussions(string make, string model, int year) =>
        WithQuery("/", ("make", make), ("model", model), ("year", Invariant(year)));

    public static string VehiclePhoto(string make, string model, int year) =>
        WithQuery(
            "/api/car-photos",
            ("make", make),
            ("model", model),
            ("year", Invariant(year)));

    private static string Invariant(int value) =>
        value.ToString(CultureInfo.InvariantCulture);

    private static string WithQuery(
        string url, params (string Key, string? Value)[] parameters)
    {
        var values = parameters
            .Where(parameter => parameter.Value is not null)
            .Select(parameter => new KeyValuePair<string, string?>(
                parameter.Key, parameter.Value))
            .ToArray();
        if (values.Length == 0)
        {
            return url;
        }

        return QueryHelpers.AddQueryString(url, values);
    }
}
