using Models;
using Npgsql;
using Data;
using Data.Extensions;
using Logic.DependencyInjection;
using Shared;
using Logic.Interfaces;
using Microsoft.AspNetCore.Identity;
using Models.Entities;
using SqlQueryBuilderAot.Enums;
using SqlQueryBuilderAot.Rendering.Plans;

namespace Logic.Services;

public sealed class RegistrationService(
    DatabaseContext database,
    ILookupNormalizer normalizer,
    IPasswordHasher<ApplicationUser> passwordHasher,
    RoleManager<ApplicationRole> roleManager,
    SqlQueryPipeline pipeline,
    IRegistrationCoordinator coordinator) : IRegistrationService, IApplicationScoped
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
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        var roleInitializationError = await EnsureDefaultRolesAsync();
        if (roleInitializationError is not null)
        {
            return (null, roleInitializationError);
        }

        using var registrationLease = await coordinator.AcquireAsync(cancellationToken);
        try
        {
            await database.ExecuteInTransactionAsync(
                async context =>
                {
                    var firstUserQuery = pipeline.Build(builder =>
                        builder.CreateSelect<UserRow>()
                            .Select([row => row.Id]).Limit(1));
                    var firstUser =
                        await context.ExecuteAsync(firstUserQuery,
                            (connection, transaction) => connection.QuerySingleOrDefaultAsync<Guid?>(
                                firstUserQuery.Sql, firstUserQuery.ToDapperParameters(cancellationToken),
                                transaction),
                            cancellationToken) is null;

                    var insertUser = pipeline.Build(builder =>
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
                            .Value(row => row.CreatedAt, user.CreatedAt));
                    await context.ExecuteAsync(insertUser, cancellationToken);

                    var assignedRole =
                        firstUser ? RoleNames.Admin : RoleNames.User;
                    var insertRole = pipeline.Build(builder =>
                        builder.CreateInsert<UserRoleRow>()
                            .Value(row => row.Id, Guid.NewGuid())
                            .Value(row => row.UserId, user.Id)
                            .Value(row => row.RoleName, assignedRole));
                    await context.ExecuteAsync(insertRole, cancellationToken);
                },
                cancellationToken);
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
