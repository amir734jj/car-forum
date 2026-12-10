namespace Api.Endpoints.Interfaces;

internal interface IEndpointRegistrar
{
    static abstract void MapEndpoints(IEndpointRouteBuilder endpoints);
}
