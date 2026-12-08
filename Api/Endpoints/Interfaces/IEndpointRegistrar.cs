namespace Api.Endpoints.Interfaces;

public interface IEndpointRegistrar
{
    static abstract void MapEndpoints(IEndpointRouteBuilder endpoints);
}
