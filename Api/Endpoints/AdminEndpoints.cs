using Models;
using Logic.Services;
using Shared;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin")
            .RequireAuthorization(RoleNames.Admin)
            .WithTags("Administration");

        group.MapGet("/config", async (
            IGlobalConfigService config, CancellationToken cancellationToken) =>
            TypedResults.Ok(await config.GetAsync(cancellationToken)))
            .WithSummary("Get global configuration");

        group.MapPut("/config", async (
            GlobalConfig request,
            IGlobalConfigService config,
            CancellationToken cancellationToken) =>
        {
            await config.SaveAsync(request, cancellationToken);
            return TypedResults.NoContent();
        }).WithSummary("Save global configuration");

        group.MapGet("/users", async (
            IAdminService adminService,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await adminService.GetUsersAsync(cancellationToken)))
            .WithSummary("List users and roles");

        group.MapPut("/users/{id:guid}/role", async Task<Results<
                NoContent, NotFound>> (
            Guid id,
            UpdateUserRoleRequest request,
            IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            var updated = await adminService.UpdateRoleAsync(
                id, request.IsAdmin, cancellationToken);
            return updated ? TypedResults.NoContent() : TypedResults.NotFound();
        }).WithSummary("Promote or demote a user");
    }
}
