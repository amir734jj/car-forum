using Models;
using Npgsql;
using Data;
using Logic.DependencyInjection;
using Shared;
using Logic.Interfaces;
using Microsoft.AspNetCore.Identity;
using Models.Entities;
using SqlQueryBuilderAot.Enums;

namespace Logic.Services;

internal sealed class RegistrationService(
    DatabaseContext database,
    ILookupNormalizer normalizer,
    IPasswordHasher<ApplicationUser> passwordHasher,
    RoleManager<ApplicationRole> roleManager,
    UserManager<ApplicationUser> userManager) : IRegistrationService, IApplicationScoped
{
    public async Task<(ApplicationUser? User, string? Error)> RegisterAsync(
        RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            NormalizedUserName = normalizer.NormalizeName(email),
            Email = email,
            NormalizedEmail = normalizer.NormalizeEmail(email),
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            DisplayName = request.DisplayName.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        foreach (var validator in userManager.PasswordValidators)
        {
            var validation = await validator.ValidateAsync(userManager, user, request.Password);
            if (!validation.Succeeded)
            {
                return (null, "Use at least 8 characters, including uppercase and lowercase letters and a number.");
            }
        }

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        var roleInitializationError = await EnsureDefaultRolesAsync();
        if (roleInitializationError is not null)
        {
            return (null, roleInitializationError);
        }

        try
        {
            await database.ExecuteInTransactionAsync<object?>(
                async context =>
                {
                    var firstUserQuery = database.Build(builder =>
                        builder.CreateSelect<UserRow>()
                            .Select([row => row.Id]).Limit(1));
                    var firstUser = await context.ExecuteAsync(firstUserQuery, command => command.Connection.QuerySingleOrDefaultAsync<Guid?>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "RegistrationService.RegisterAsync") is null;

                    var insertUser = database.Build(builder =>
                        builder.CreateInsert<UserRow>()
                            .Value(row => row.Id, user.Id)
                            .Value(row => row.UserName, user.UserName)
                            .Value(row => row.NormalizedUserName, user.NormalizedUserName)
                            .Value(row => row.Email, user.Email)
                            .Value(row => row.NormalizedEmail, user.NormalizedEmail)
                            .Value(row => row.EmailConfirmed, true)
                            .Value(row => row.PasswordHash, user.PasswordHash)
                            .Value(row => row.SecurityStamp, user.SecurityStamp)
                            .Value(row => row.ConcurrencyStamp, user.ConcurrencyStamp)
                            .Value(row => row.DisplayName, user.DisplayName)
                            .Value(row => row.Bio, user.Bio)
                            .Value(row => row.IsDisabled, user.IsDisabled)
                            .Value(row => row.AvatarObjectKey, null)
                            .Value(row => row.CreatedAt, user.CreatedAt));
                    await context.ExecuteAsync(insertUser, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "RegistrationService.RegisterAsync");

                    var assignedRole =
                        firstUser ? RoleNames.Admin : RoleNames.User;
                    var insertRole = database.Build(builder =>
                        builder.CreateInsert<UserRoleRow>()
                            .Value(row => row.Id, Guid.NewGuid())
                            .Value(row => row.UserId, user.Id)
                            .Value(row => row.RoleName, assignedRole));
                    await context.ExecuteAsync(insertRole, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "RegistrationService.RegisterAsync");
                    return null;
                },
                cancellationToken, name: "RegistrationService.RegisterAsync");
            return (user, null);
        }
        catch (PostgresException ex) when (
            ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return (null, "An account with that email already exists.");
        }
    }

    private async Task<string?> EnsureDefaultRolesAsync()
    {
        foreach (var roleName in new[] { RoleNames.Admin, RoleNames.User })
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new ApplicationRole
            {
                Id = Guid.NewGuid(),
                Name = roleName,
                ConcurrencyStamp = Guid.NewGuid().ToString()
            });
            if (!result.Succeeded)
            {
                return string.Join(" ", result.Errors.Select(error => error.Description));
            }
        }

        return null;
    }
}
