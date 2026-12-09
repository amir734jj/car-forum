using Logic.DependencyInjection;
using Api.Endpoints.Interfaces;
using ServiceScan.SourceGenerator;

namespace Api.Endpoints;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class EndpointAttribute : Attribute;

[Endpoint]
public sealed class AuthEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        AuthEndpoints.MapAuthEndpoints(endpoints);
}

[Endpoint]
public sealed class CatalogEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        CatalogEndpoints.MapCatalogEndpoints(endpoints);
}

[Endpoint]
public sealed class ForumEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        ForumEndpoints.MapForumEndpoints(endpoints);
}

[Endpoint]
public sealed class AdminEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        AdminEndpoints.MapAdminEndpoints(endpoints);
}

[Endpoint]
public sealed class ImageEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        ImageEndpoints.MapImageEndpoints(endpoints);
}

[Endpoint]
public sealed class BrandingEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        BrandingEndpoints.MapBrandingEndpoints(endpoints);
}

[Endpoint]
public sealed class UserEndpointRegistrar : IEndpointRegistrar
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints) =>
        UserEndpoints.MapUserEndpoints(endpoints);
}

public static partial class EndpointExtensions
{
    [ScanForTypes(
        AttributeFilter = typeof(EndpointAttribute),
        Handler = nameof(IEndpointRegistrar.MapEndpoints))]
    public static partial void MapApplicationEndpoints(this IEndpointRouteBuilder endpoints);
}
