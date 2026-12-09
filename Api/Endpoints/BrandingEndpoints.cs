using Shared;

namespace Api.Endpoints;

internal static class BrandingEndpoints
{
    private const string CacheTag = "\"car-forum-favicon-v1\"";

    internal static void MapBrandingEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/branding/theme", async (
            IGlobalConfigService config,
            CancellationToken cancellationToken) =>
            Results.Text((await config.GetAsync(cancellationToken)).Theme, "text/plain"))
            .AllowAnonymous()
            .WithTags("Branding")
            .WithSummary("Get the configured Bootstrap theme");

        app.MapGet("/api/branding/favicon.svg", (HttpContext context) =>
        {
            if (context.Request.Headers.IfNoneMatch.Contains(CacheTag))
            {
                context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
                context.Response.Headers.ETag = CacheTag;
                return Results.StatusCode(StatusCodes.Status304NotModified);
            }

            const string icon = """
                <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">
                  <rect width="64" height="64" rx="16" fill="#0b2f57"/>
                  <path d="M19 15c9-8 23-5 29 3 3 4 3 9 2 14l-4 8c-2 5-7 8-12 8h-8c-6 0-11-4-12-10l2-9c1-5 1-10 3-14Z"
                        fill="#087fe8"/>
                  <path d="M15 31h34l-4-10-7-7H26l-8 8-3 9Z" fill="#fff" stroke="#071d35" stroke-width="3"/>
                  <path d="m23 36 8 5 10-6" fill="none" stroke="#fff" stroke-width="3" stroke-linecap="round"/>
                  <circle cx="21" cy="41" r="4" fill="#071d35"/>
                  <circle cx="43" cy="41" r="4" fill="#071d35"/>
                  <path d="M48 43 40 54l17-10" fill="#087fe8"/>
                </svg>
                """;

            context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            context.Response.Headers.ETag = CacheTag;
            return Results.Text(icon, ImageMediaTypes.Svg);
        })
        .AllowAnonymous()
        .WithTags("Branding")
        .WithSummary("Get the generated Car Forum favicon");
    }
}
