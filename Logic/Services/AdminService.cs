using Data;
using Logic.DependencyInjection;
using Models;
using Shared;
using Logic.Interfaces;
using Models.Entities;
using SqlQueryBuilderAot.Enums;

namespace Logic.Services;

internal sealed class AdminService(
    DatabaseContext database,
    IImageService images) : IAdminService, IApplicationScoped
{
    public async Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(
        CancellationToken cancellationToken)
    {
        var usersQuery = database.Build(builder => builder.CreateSelect<UserRow>()
            .Select(
                user => user.Id,
                user => user.Email,
                user => user.DisplayName,
                user => user.IsDisabled)
            .JoinSubquery<UserRoleRow, AdminRoleRow>(
                JoinType.Left,
                roles => roles
                    .Select(
                        role => role.UserId,
                        role => role.RoleName)
                    .Where(
                        role => role.RoleName,
                        WhereOperator.Equal,
                        RoleNames.Admin),
                (user, role) => role.UserId == user.Id)
            .Select<AdminRoleRow>(role => role.RoleName)
            .OrderBy(user => user.CreatedAt));

        var users = (await database.ExecuteAsync(usersQuery, command => command.Connection.QueryAsync<AdminUserRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.GetUsersAsync")).ToList();
        var result = new List<AdminUserResponse>(users.Count);
        foreach (var user in users)
        {
            result.Add(new(
                user.Id,
                user.Email ?? "",
                user.DisplayName,
                string.Equals(
                    user.RoleName,
                    RoleNames.Admin,
                    StringComparison.Ordinal),
                user.IsDisabled));
        }
        return result;
    }

    public async Task<bool> UpdateRoleAsync(
        Guid actorId, Guid userId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (actorId == userId)
        {
            throw new InvalidOperationException("Administrators cannot change their own role.");
        }

        return await database.ExecuteInTransactionAsync(
            async context =>
            {
                var existsQuery = database.Build(builder =>
                    builder.CreateSelect<UserRow>()
                        .Select([row => row.Id])
                        .Where(row => row.Id, WhereOperator.Equal, userId)
                        .Limit(1));
                var exists = await context.ExecuteAsync(existsQuery, command => command.Connection.QuerySingleOrDefaultAsync<Guid?>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.UpdateRoleAsync");
                if (exists is null)
                {
                    return false;
                }

                var removeRole = database.Build(builder =>
                    builder.CreateDelete<UserRoleRow>()
                        .Where(row => row.UserId, WhereOperator.Equal, userId)
                        .AndWhere(
                            row => row.RoleName,
                            WhereOperator.In,
                            new[] { RoleNames.Admin, RoleNames.User }));
                await context.ExecuteAsync(removeRole, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.UpdateRoleAsync");
                var addRole = database.Build(builder =>
                    builder.CreateInsert<UserRoleRow>()
                        .Value(row => row.Id, Guid.NewGuid())
                        .Value(row => row.UserId, userId)
                        .Value(
                            row => row.RoleName,
                            isAdmin ? RoleNames.Admin : RoleNames.User));
                await context.ExecuteAsync(addRole, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.UpdateRoleAsync");

                var updateSecurityStamp = database.Build(builder =>
                    builder.CreateUpdate<UserRow>()
                        .Set(row => row.SecurityStamp, Guid.NewGuid().ToString("N"))
                        .Where(row => row.Id, WhereOperator.Equal, userId));
                await context.ExecuteAsync(updateSecurityStamp, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.UpdateRoleAsync");

                return true;
            },
            cancellationToken, name: "AdminService.UpdateRoleAsync");
    }

    public async Task<bool> UpdateUserDisabledAsync(
        Guid userId, bool isDisabled, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateUpdate<UserRow>()
            .Set(row => row.IsDisabled, isDisabled)
            .Set(row => row.SecurityStamp, Guid.NewGuid().ToString("N"))
            .Where(row => row.Id, WhereOperator.Equal, userId));
        return await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.UpdateUserDisabledAsync") > 0;
    }

    public async Task<bool> DeletePostAsync(
        Guid postId, CancellationToken cancellationToken)
    {
        return await database.ExecuteInTransactionAsync(
            async context =>
            {
                await images.DeleteAttachmentsAsync(
                    context, AttachmentType.Post, [postId], cancellationToken);
                var commentIdsQuery = database.Build(builder =>
                    builder.CreateSelect<CommentRow>()
                        .Select([row => row.Id])
                        .Where(row => row.PostId, WhereOperator.Equal, postId));
                var commentIds = (await context.ExecuteAsync(commentIdsQuery, command => command.Connection.QueryAsync<Guid>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.DeletePostAsync")).ToArray();
                if (commentIds.Length > 0)
                {
                    await images.DeleteAttachmentsAsync(
                        context, AttachmentType.Comment, commentIds, cancellationToken);
                    var deleteCommentLikes = database.Build(builder =>
                        builder.CreateDelete<CommentLikeRow>()
                            .Where(row => row.CommentId, WhereOperator.In, commentIds));
                    await context.ExecuteAsync(deleteCommentLikes, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.DeletePostAsync");
                }
                var deletePostLikes = database.Build(builder =>
                    builder.CreateDelete<PostLikeRow>()
                        .Where(row => row.PostId, WhereOperator.Equal, postId));
                await context.ExecuteAsync(deletePostLikes, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.DeletePostAsync");
                var deleteComments = database.Build(builder =>
                    builder.CreateDelete<CommentRow>()
                        .Where(row => row.PostId, WhereOperator.Equal, postId));
                await context.ExecuteAsync(deleteComments, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.DeletePostAsync");

                var deletePost = database.Build(builder =>
                    builder.CreateDelete<PostRow>()
                        .Where(row => row.Id, WhereOperator.Equal, postId));
                return await context.ExecuteAsync(deletePost, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.DeletePostAsync") > 0;
            },
            cancellationToken, name: "AdminService.DeletePostAsync");
    }

    public async Task<bool> DeleteCommentAsync(
        Guid commentId, CancellationToken cancellationToken)
    {
        return await database.ExecuteInTransactionAsync(async context =>
        {
            await images.DeleteAttachmentsAsync(
                context, AttachmentType.Comment, [commentId], cancellationToken);
            var deleteLikes = database.Build(builder =>
                builder.CreateDelete<CommentLikeRow>()
                    .Where(row => row.CommentId, WhereOperator.Equal, commentId));
            await context.ExecuteAsync(deleteLikes, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.DeleteCommentAsync");
            var query = database.Build(builder =>
                builder.CreateDelete<CommentRow>()
                    .Where(row => row.Id, WhereOperator.Equal, commentId));
            return await context.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "AdminService.DeleteCommentAsync") > 0;
        }, cancellationToken, name: "AdminService.DeleteCommentAsync");
    }

}
