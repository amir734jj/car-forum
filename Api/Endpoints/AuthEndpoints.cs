using Models;
using Logic.Services;
using Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Logic.Interfaces;
using Models.Entities;

namespace Api.Endpoints;

/// <summary>Describes a registration conflict.</summary>
public sealed record RegistrationErrorResponse(string? Error);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(IEndpointRouteBuilder app)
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
            if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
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

        group.MapGet("/me", async Task<Results<
                Ok<UserResponse>, UnauthorizedHttpResult>> (
            HttpContext context,
            UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.GetUserAsync(context.User);
            return user is null
                ? TypedResults.Unauthorized()
                : TypedResults.Ok(await ToResponseAsync(user, userManager));
        }).RequireAuthorization()
          .WithSummary("Get the current user");
    }

    private static async Task<UserResponse> ToResponseAsync(
        ApplicationUser user, UserManager<ApplicationUser> userManager) =>
        new(user.Id, user.Email ?? "", user.DisplayName,
            $"/api/users/{user.Id}/avatar",
            await userManager.IsInRoleAsync(user, RoleNames.Admin));
}
