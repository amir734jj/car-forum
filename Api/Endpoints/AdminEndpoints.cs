using Models;
using Models.Entities;
using Logic.Services;
using Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace Api.Endpoints;

internal static class AdminEndpoints
{
    internal static void MapAdminEndpoints(IEndpointRouteBuilder app)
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

        group.MapDelete("/posts/{id:guid}", async Task<Results<NoContent, NotFound>> (
            Guid id,
            IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            var deleted = await adminService.DeletePostAsync(id, cancellationToken);
            return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
        })
            .WithSummary("Delete a discussion")
            .WithDescription("Administrators can permanently delete a discussion and all its comments in one transaction.");

        group.MapDelete("/comments/{id:guid}", async Task<Results<NoContent, NotFound>> (
            Guid id,
            IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            var deleted = await adminService.DeleteCommentAsync(id, cancellationToken);
            return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
        })
            .WithSummary("Delete a comment")
            .WithDescription("Administrators can permanently delete an individual comment.");

        group.MapGet("/users", async (
            IAdminService adminService,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await adminService.GetUsersAsync(cancellationToken)))
            .WithSummary("List users and roles");

        group.MapPut("/users/{id:guid}/role", async Task<Results<
                NoContent, BadRequest<string>, NotFound, UnauthorizedHttpResult>> (
            Guid id,
            UpdateUserRoleRequest request,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            var actor = await users.GetUserAsync(context.User);
            if (actor is null)
            {
                return TypedResults.Unauthorized();
            }
            if (actor.Id == id)
            {
                return TypedResults.BadRequest("You cannot change your own role.");
            }

            var updated = await adminService.UpdateRoleAsync(
                actor.Id, id, request.IsAdmin, cancellationToken);
            return updated ? TypedResults.NoContent() : TypedResults.NotFound();
        }).WithSummary("Promote or demote a user");
    }
}
