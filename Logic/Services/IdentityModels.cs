using Microsoft.AspNetCore.Identity;
using Data;
using Logic.DependencyInjection;
using Models;
using Models.Entities;
using Npgsql;
using SqlQueryBuilderAot.Enums;

namespace Logic.Services;

internal sealed class DapperUserStore(
    DatabaseContext database) :
    IUserStore<ApplicationUser>,
    IUserPasswordStore<ApplicationUser>,
    IUserEmailStore<ApplicationUser>,
    IUserSecurityStampStore<ApplicationUser>,
    IUserRoleStore<ApplicationUser>
{
    public void Dispose() { }

    public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken cancellationToken) =>
        Task.FromResult(user.Id.ToString());

    public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) =>
        Task.FromResult(user.UserName);

    public Task SetUserNameAsync(ApplicationUser user, string? userName, CancellationToken cancellationToken)
    {
        user.UserName = userName;
        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) =>
        Task.FromResult(user.NormalizedUserName);

    public Task SetNormalizedUserNameAsync(
        ApplicationUser user, string? normalizedName, CancellationToken cancellationToken)
    {
        user.NormalizedUserName = normalizedName;
        return Task.CompletedTask;
    }

    public async Task<IdentityResult> CreateAsync(
        ApplicationUser user, CancellationToken cancellationToken)
    {
        try
        {
            var query = database.Build(builder => builder.CreateInsert<UserRow>()
                .Value(row => row.Id, user.Id)
                .Value(row => row.UserName, user.UserName)
                .Value(row => row.NormalizedUserName, user.NormalizedUserName)
                .Value(row => row.Email, user.Email)
                .Value(row => row.NormalizedEmail, user.NormalizedEmail)
                .Value(row => row.EmailConfirmed, user.EmailConfirmed)
                .Value(row => row.PasswordHash, user.PasswordHash)
                .Value(row => row.SecurityStamp, user.SecurityStamp)
                .Value(row => row.ConcurrencyStamp, user.ConcurrencyStamp)
                .Value(row => row.DisplayName, user.DisplayName)
                .Value(row => row.Bio, user.Bio)
                .Value(row => row.IsDisabled, user.IsDisabled)
                .Value(row => row.AvatarObjectKey, user.AvatarObjectKey)
                .Value(row => row.CreatedAt, user.CreatedAt));
            await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.CreateAsync");
            return IdentityResult.Success;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "DuplicateUser",
                Description = "An account with that email already exists."
            });
        }
    }

    public async Task<IdentityResult> UpdateAsync(
        ApplicationUser user, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateUpdate<UserRow>()
            .Set(row => row.UserName, user.UserName)
            .Set(row => row.NormalizedUserName, user.NormalizedUserName)
            .Set(row => row.Email, user.Email)
            .Set(row => row.NormalizedEmail, user.NormalizedEmail)
            .Set(row => row.EmailConfirmed, user.EmailConfirmed)
            .Set(row => row.PasswordHash, user.PasswordHash)
            .Set(row => row.SecurityStamp, user.SecurityStamp)
            .Set(row => row.ConcurrencyStamp, user.ConcurrencyStamp)
            .Set(row => row.DisplayName, user.DisplayName)
            .Set(row => row.Bio, user.Bio)
            .Set(row => row.IsDisabled, user.IsDisabled)
            .Set(row => row.AvatarObjectKey, user.AvatarObjectKey)
            .Where(row => row.Id, WhereOperator.Equal, user.Id));
        await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.UpdateAsync");
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> DeleteAsync(
        ApplicationUser user, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateDelete<UserRow>()
            .Where(row => row.Id, WhereOperator.Equal, user.Id));
        await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.DeleteAsync");
        return IdentityResult.Success;
    }

    public async Task<ApplicationUser?> FindByIdAsync(
        string userId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(userId, out var id))
        {
            return null;
        }

        var query = database.Build(builder => builder.CreateSelect<UserRow>()
            .SelectAll()
            .Where(row => row.Id, WhereOperator.Equal, id));
        var result = await database.ExecuteAsync(query, command => command.Connection.QuerySingleOrDefaultAsync<UserRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.FindByIdAsync");
        return result?.ToIdentityUser();
    }

    public async Task<ApplicationUser?> FindByNameAsync(
        string normalizedUserName, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<UserRow>()
            .SelectAll()
            .Where(row => row.NormalizedUserName, WhereOperator.Equal, normalizedUserName));
        var result = await database.ExecuteAsync(query, command => command.Connection.QuerySingleOrDefaultAsync<UserRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.FindByNameAsync");
        return result?.ToIdentityUser();
    }

    public Task SetPasswordHashAsync(
        ApplicationUser user, string? passwordHash, CancellationToken cancellationToken)
    {
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    public Task<string?> GetPasswordHashAsync(
        ApplicationUser user, CancellationToken cancellationToken) =>
        Task.FromResult(user.PasswordHash);

    public Task<bool> HasPasswordAsync(ApplicationUser user, CancellationToken cancellationToken) =>
        Task.FromResult(user.PasswordHash is not null);

    public Task SetEmailAsync(ApplicationUser user, string? email, CancellationToken cancellationToken)
    {
        user.Email = email;
        return Task.CompletedTask;
    }

    public Task<string?> GetEmailAsync(ApplicationUser user, CancellationToken cancellationToken) =>
        Task.FromResult(user.Email);

    public Task<bool> GetEmailConfirmedAsync(
        ApplicationUser user, CancellationToken cancellationToken) =>
        Task.FromResult(user.EmailConfirmed);

    public Task SetEmailConfirmedAsync(
        ApplicationUser user, bool confirmed, CancellationToken cancellationToken)
    {
        user.EmailConfirmed = confirmed;
        return Task.CompletedTask;
    }

    public async Task<ApplicationUser?> FindByEmailAsync(
        string normalizedEmail, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<UserRow>()
            .SelectAll()
            .Where(row => row.NormalizedEmail, WhereOperator.Equal, normalizedEmail));
        var result = await database.ExecuteAsync(query, command => command.Connection.QuerySingleOrDefaultAsync<UserRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.FindByEmailAsync");
        return result?.ToIdentityUser();
    }

    public Task<string?> GetNormalizedEmailAsync(
        ApplicationUser user, CancellationToken cancellationToken) =>
        Task.FromResult(user.NormalizedEmail);

    public Task SetNormalizedEmailAsync(
        ApplicationUser user, string? normalizedEmail, CancellationToken cancellationToken)
    {
        user.NormalizedEmail = normalizedEmail;
        return Task.CompletedTask;
    }

    public Task SetSecurityStampAsync(
        ApplicationUser user, string stamp, CancellationToken cancellationToken)
    {
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }

    public Task<string?> GetSecurityStampAsync(
        ApplicationUser user, CancellationToken cancellationToken) =>
        Task.FromResult(user.SecurityStamp);

    public async Task AddToRoleAsync(
        ApplicationUser user, string roleName, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateInsert<UserRoleRow>()
            .Value(row => row.Id, Guid.NewGuid())
            .Value(row => row.UserId, user.Id)
            .Value(row => row.RoleName, RoleNames.Canonicalize(roleName))
            .OnConflict().DoNothing());
        await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.AddToRoleAsync");
    }

    public async Task RemoveFromRoleAsync(
        ApplicationUser user, string roleName, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateDelete<UserRoleRow>()
            .Where(row => row.UserId, WhereOperator.Equal, user.Id)
            .AndWhere(row => row.RoleName, WhereOperator.Equal, RoleNames.Canonicalize(roleName)));
        await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.RemoveFromRoleAsync");
    }

    public async Task<IList<string>> GetRolesAsync(
        ApplicationUser user, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<UserRoleRow>()
            .Select([row => row.RoleName])
            .Where(row => row.UserId, WhereOperator.Equal, user.Id)
            .OrderBy(row => row.RoleName));
        return (await database.ExecuteAsync(query, command => command.Connection.QueryAsync<string>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.GetRolesAsync")).ToList();
    }

    public async Task<bool> IsInRoleAsync(
        ApplicationUser user, string roleName, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<UserRoleRow>()
            .Select([row => row.UserId])
            .Where(row => row.UserId, WhereOperator.Equal, user.Id)
            .AndWhere(row => row.RoleName, WhereOperator.Equal, RoleNames.Canonicalize(roleName))
            .Limit(1));
        var match = await database.ExecuteAsync(query, command => command.Connection.QuerySingleOrDefaultAsync<Guid?>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.IsInRoleAsync");
        return match is not null;
    }

    public async Task<IList<ApplicationUser>> GetUsersInRoleAsync(
        string roleName, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<UserRoleRow>()
            .Join<UserRow>(JoinType.Inner, (role, user) => role.UserId == user.Id)
            .Select<UserRow>(
                user => user.Id,
                user => user.UserName,
                user => user.NormalizedUserName,
                user => user.Email,
                user => user.NormalizedEmail,
                user => user.EmailConfirmed,
                user => user.PasswordHash,
                user => user.SecurityStamp,
                user => user.ConcurrencyStamp,
                user => user.DisplayName,
                user => user.Bio,
                user => user.IsDisabled,
                user => user.AvatarObjectKey,
                user => user.CreatedAt)
            .Where(row => row.RoleName, WhereOperator.Equal, RoleNames.Canonicalize(roleName)));
        var users = await database.ExecuteAsync(query, command => command.Connection.QueryAsync<UserRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperUserStore.GetUsersInRoleAsync");
        return users.Select(user => user.ToIdentityUser()).ToList();
    }
}

internal sealed class DapperRoleStore(
    DatabaseContext database) : IRoleStore<ApplicationRole>
{
    public void Dispose() { }

    public async Task<IdentityResult> CreateAsync(
        ApplicationRole role, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateInsert<RoleRow>()
            .Value(row => row.Id, role.Id)
            .Value(row => row.Name, role.Name)
            .Value(row => row.NormalizedName, role.NormalizedName)
            .Value(row => row.ConcurrencyStamp, role.ConcurrencyStamp));
        await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperRoleStore.CreateAsync");
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(
        ApplicationRole role, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateUpdate<RoleRow>()
            .Set(row => row.Name, role.Name)
            .Set(row => row.NormalizedName, role.NormalizedName)
            .Set(row => row.ConcurrencyStamp, role.ConcurrencyStamp)
            .Where(row => row.Id, WhereOperator.Equal, role.Id));
        await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperRoleStore.UpdateAsync");
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> DeleteAsync(
        ApplicationRole role, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateDelete<RoleRow>()
            .Where(row => row.Id, WhereOperator.Equal, role.Id));
        await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperRoleStore.DeleteAsync");
        return IdentityResult.Success;
    }

    public Task<string> GetRoleIdAsync(
        ApplicationRole role, CancellationToken cancellationToken) =>
        Task.FromResult(role.Id.ToString());

    public Task<string?> GetRoleNameAsync(
        ApplicationRole role, CancellationToken cancellationToken) =>
        Task.FromResult(role.Name);

    public Task SetRoleNameAsync(
        ApplicationRole role, string? roleName, CancellationToken cancellationToken)
    {
        role.Name = roleName;
        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedRoleNameAsync(
        ApplicationRole role, CancellationToken cancellationToken) =>
        Task.FromResult(role.NormalizedName);

    public Task SetNormalizedRoleNameAsync(
        ApplicationRole role, string? normalizedName, CancellationToken cancellationToken)
    {
        role.NormalizedName = normalizedName;
        return Task.CompletedTask;
    }

    public async Task<ApplicationRole?> FindByIdAsync(
        string roleId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(roleId, out var id))
        {
            return null;
        }

        var query = database.Build(builder => builder.CreateSelect<RoleRow>()
            .SelectAll()
            .Where(row => row.Id, WhereOperator.Equal, id));
        return Map(await database.ExecuteAsync(query, command => command.Connection.QuerySingleOrDefaultAsync<RoleRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperRoleStore.FindByIdAsync"));
    }

    public async Task<ApplicationRole?> FindByNameAsync(
        string normalizedRoleName, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<RoleRow>()
            .SelectAll()
            .Where(
                row => row.NormalizedName,
                WhereOperator.Equal,
                normalizedRoleName));
        return Map(await database.ExecuteAsync(query, command => command.Connection.QuerySingleOrDefaultAsync<RoleRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DapperRoleStore.FindByNameAsync"));
    }

    private static ApplicationRole? Map(RoleRow? row) =>
        row is null ? null : new ApplicationRole
        {
            Id = row.Id,
            Name = row.Name,
            NormalizedName = row.NormalizedName,
            ConcurrencyStamp = row.ConcurrencyStamp
        };
}

