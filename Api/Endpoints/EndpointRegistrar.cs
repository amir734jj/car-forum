using ServiceScan.SourceGenerator;

namespace Api.Endpoints;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
internal sealed class EndpointAttribute : Attribute;

[Endpoint]
internal sealed class AuthEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        AuthEndpoints.MapAuthEndpoints(endpoints);
}

[Endpoint]
internal sealed class CatalogEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        CatalogEndpoints.MapCatalogEndpoints(endpoints);
}

[Endpoint]
internal sealed class ForumEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        ForumEndpoints.MapForumEndpoints(endpoints);
}

[Endpoint]
internal sealed class AdminEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        AdminEndpoints.MapAdminEndpoints(endpoints);
}

[Endpoint]
internal sealed class ImageEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        AttachmentEndpoints.MapAttachmentEndpoints(endpoints);
}

[Endpoint]
internal sealed class BrandingEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        BrandingEndpoints.MapBrandingEndpoints(endpoints);
}

[Endpoint]
internal sealed class TopCarsEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        TopCarsEndpoints.MapTopCarsEndpoints(endpoints);
}

[Endpoint]
internal sealed class UserEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        UserEndpoints.MapUserEndpoints(endpoints);
}

internal static partial class EndpointExtensions
{
    [ScanForTypes(
        AttributeFilter = typeof(EndpointAttribute),
        Handler = nameof(IEndpointRegistrar.MapEndpoints))]
    internal static partial void MapApplicationEndpoints(this IEndpointRouteBuilder endpoints);
}
