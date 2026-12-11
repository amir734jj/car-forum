using Models;
using Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Models.Entities;
using System.Security.Claims;

namespace Api.Endpoints;

internal static class AuthEndpoints
{
    internal static void MapAuthEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication");

        group.MapPost("/register", async Task<Results<
                Created<AuthResponse>, Conflict<RegistrationErrorResponse>>> (
            RegisterRequest request,
            IRegistrationService registration,
            IJwtTokenService tokens,
            UserManager<ApplicationUser> userManager,
            CancellationToken cancellationToken) =>
        {
            var (user, error) = await registration.RegisterAsync(request, cancellationToken);
            if (user is null)
            {
                return TypedResults.Conflict(new RegistrationErrorResponse(error));
            }

            return TypedResults.Created(
                "/api/auth/me",
                new AuthResponse(
                    await ToResponseAsync(user, userManager),
                    await tokens.CreateTokenAsync(user, cancellationToken)));
        }).WithSummary("Register and sign in a forum user");

        group.MapPost("/login", async Task<Results<
                Ok<AuthResponse>, UnauthorizedHttpResult>> (
            LoginRequest request,
            IJwtTokenService tokens,
            UserManager<ApplicationUser> userManager,
            CancellationToken cancellationToken) =>
        {
            var user = await userManager.FindByEmailAsync(request.Email.Trim());
            if (user is null || user.IsDisabled
                || !await userManager.CheckPasswordAsync(user, request.Password))
            {
                return TypedResults.Unauthorized();
            }

            return TypedResults.Ok(new AuthResponse(
                await ToResponseAsync(user, userManager),
                await tokens.CreateTokenAsync(user, cancellationToken)));
        }).WithSummary("Sign in with email and password");

        group.MapPost("/logout", () => TypedResults.NoContent())
          .RequireAuthorization()
          .WithSummary("Sign out");

        group.MapPost("/view-as/restore", async Task<Results<
                Ok<AuthResponse>, UnauthorizedHttpResult, BadRequest<string>>> (
            HttpContext context,
            UserManager<ApplicationUser> userManager,
            IJwtTokenService tokens,
            CancellationToken cancellationToken) =>
        {
            var viewAsAdminId = context.User.FindFirstValue(IJwtTokenService.ViewAsAdminClaimType);
            var viewAsAdminSecurityStamp =
                context.User.FindFirstValue(IJwtTokenService.ViewAsAdminSecurityStampClaimType);
            if (!Guid.TryParse(viewAsAdminId, out var adminId)
                || string.IsNullOrWhiteSpace(viewAsAdminSecurityStamp))
            {
                return TypedResults.BadRequest("This is not a view-as session.");
            }

            var admin = await userManager.FindByIdAsync(adminId.ToString());
            if (admin is null || admin.IsDisabled
                || !await userManager.IsInRoleAsync(admin, RoleNames.Admin)
                || !string.Equals(
                    admin.SecurityStamp,
                    viewAsAdminSecurityStamp,
                    StringComparison.Ordinal))
            {
                return TypedResults.Unauthorized();
            }

            return TypedResults.Ok(new AuthResponse(
                await ToResponseAsync(admin, userManager),
                await tokens.CreateTokenAsync(admin, cancellationToken)));
        }).RequireAuthorization()
          .WithSummary("Restore the administrator session from view-as");

        group.MapGet("/me", async Task<Results<
                Ok<UserResponse>, UnauthorizedHttpResult>> (
            HttpContext context,
            UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.GetUserAsync(context.User);
            return user is null
                ? TypedResults.Unauthorized()
                : TypedResults.Ok(await ToResponseAsync(
                    user,
                    userManager,
                    context.User.FindFirstValue(IJwtTokenService.ViewAsAdminClaimType) is not null));
        }).RequireAuthorization()
          .WithSummary("Get the current user");

        group.MapPut("/profile", async Task<Results<
                Ok<UserResponse>, UnauthorizedHttpResult, BadRequest<string>>> (
            UpdateProfileRequest request,
            HttpContext context,
            UserManager<ApplicationUser> userManager,
            CancellationToken cancellationToken) =>
        {
            var user = await userManager.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            var displayName = request.DisplayName.Trim();
            if (displayName.Length < 2)
            {
                return TypedResults.BadRequest("Display name must be at least 2 characters.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            user.DisplayName = displayName;
            user.Bio = request.Bio?.Trim() ?? "";
            var result = await userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return TypedResults.BadRequest(FormatIdentityErrors(result));
            }

            return TypedResults.Ok(await ToResponseAsync(user, userManager));
        }).RequireAuthorization()
          .WithName("UpdateCurrentUserProfile")
          .WithSummary("Update the signed-in user's display name and bio")
          .WithDescription("Updates the authenticated user's display name and bio.");

        group.MapPost("/change-password", async Task<Results<
                Ok<AuthResponse>, UnauthorizedHttpResult, BadRequest<string>>> (
            ChangePasswordRequest request,
            HttpContext context,
            UserManager<ApplicationUser> userManager,
            IJwtTokenService tokens,
            CancellationToken cancellationToken) =>
        {
            var user = await userManager.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            cancellationToken.ThrowIfCancellationRequested();
            var result = await userManager.ChangePasswordAsync(
                user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded)
            {
                return TypedResults.BadRequest(FormatIdentityErrors(result));
            }

            return TypedResults.Ok(new AuthResponse(
                await ToResponseAsync(user, userManager),
                await tokens.CreateTokenAsync(user, cancellationToken)));
        }).RequireAuthorization()
          .WithName("ChangeCurrentUserPassword")
          .WithSummary("Change the signed-in user's password")
          .WithDescription("Changes the password after verifying the current password and refreshes the current access token.");
    }

    private static string FormatIdentityErrors(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(error => error.Description));

    private static async Task<UserResponse> ToResponseAsync(
        ApplicationUser user,
        UserManager<ApplicationUser> userManager,
        bool isViewingAs = false) =>
        new(user.Id, user.Email ?? "", user.DisplayName,
            user.Bio ?? "", AvatarUrls.ForUser(user.Id, user.AvatarObjectKey),
            await userManager.IsInRoleAsync(user, RoleNames.Admin),
            isViewingAs);
}
