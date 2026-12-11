using Models;
using Models.Entities;
using Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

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

        group.MapPost("/users/{id:guid}/view-as", async Task<Results<
                Ok<ViewAsResponse>, NotFound, BadRequest<string>>> (
            Guid id,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IJwtTokenService tokens,
            CancellationToken cancellationToken) =>
        {
            var actor = await users.GetUserAsync(context.User);
            if (actor is null)
            {
                return TypedResults.NotFound();
            }
            if (context.User.FindFirstValue(IJwtTokenService.ViewAsAdminClaimType) is not null)
            {
                return TypedResults.BadRequest("Nested view-as sessions are not allowed.");
            }
            if (actor.Id == id)
            {
                return TypedResults.BadRequest("You cannot view as your own account.");
            }

            var target = await users.FindByIdAsync(id.ToString());
            if (target is null)
            {
                return TypedResults.NotFound();
            }
            if (target.IsDisabled)
            {
                return TypedResults.BadRequest("Disabled accounts cannot be used for view-as sessions.");
            }
            if (string.IsNullOrWhiteSpace(actor.SecurityStamp))
            {
                return TypedResults.BadRequest("The administrator session is no longer valid.");
            }

            var user = new UserResponse(
                target.Id,
                target.Email ?? "",
                target.DisplayName,
                target.Bio ?? "",
                AvatarUrls.ForUser(target.Id, target.AvatarObjectKey),
                await users.IsInRoleAsync(target, RoleNames.Admin),
                true);
            var accessToken = await tokens.CreateTokenAsync(
                target,
                cancellationToken,
                actor.Id,
                actor.SecurityStamp);
            return TypedResults.Ok(new ViewAsResponse(user, accessToken));
        })
            .WithSummary("View the forum as another user");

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

        group.MapPut("/users/{id:guid}/disabled", async Task<Results<
                NoContent, NotFound, BadRequest<string>>> (
            Guid id,
            UpdateUserDisabledRequest request,
            HttpContext context,
            IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            if (request.IsDisabled
                && Guid.TryParse(
                    context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId)
                && adminId == id)
            {
                return TypedResults.BadRequest("You cannot disable your own account.");
            }

            var updated = await adminService.UpdateUserDisabledAsync(
                id, request.IsDisabled, cancellationToken);
            if (!updated)
            {
                return TypedResults.NotFound();
            }

            return TypedResults.NoContent();
        })
            .WithName("UpdateUserDisabled")
            .WithSummary("Enable or disable a user account")
            .WithDescription("Disabling an account prevents sign-in and invalidates its active access tokens.");
    }
}
