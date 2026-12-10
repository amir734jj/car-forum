using System.ComponentModel.DataAnnotations.Schema;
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

        var users = (await database.Query(usersQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<AdminUserRow>(sql, parameters, transaction))).ToList();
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
                var exists = await context.Query(existsQuery, cancellationToken)
                    .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<Guid?>(sql, parameters, transaction));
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
                await context.ExecuteAsync(removeRole, cancellationToken);
                var addRole = database.Build(builder =>
                    builder.CreateInsert<UserRoleRow>()
                        .Value(row => row.Id, Guid.NewGuid())
                        .Value(row => row.UserId, userId)
                        .Value(
                            row => row.RoleName,
                            isAdmin ? RoleNames.Admin : RoleNames.User));
                await context.ExecuteAsync(addRole, cancellationToken);

                var updateSecurityStamp = database.Build(builder =>
                    builder.CreateUpdate<UserRow>()
                        .Set(row => row.SecurityStamp, Guid.NewGuid().ToString("N"))
                        .Where(row => row.Id, WhereOperator.Equal, userId));
                await context.ExecuteAsync(updateSecurityStamp, cancellationToken);

                return true;
            },
            cancellationToken);
    }

    public async Task<bool> UpdateUserDisabledAsync(
        Guid userId, bool isDisabled, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateUpdate<UserRow>()
            .Set(row => row.IsDisabled, isDisabled)
            .Set(row => row.SecurityStamp, Guid.NewGuid().ToString("N"))
            .Where(row => row.Id, WhereOperator.Equal, userId));
        return await database.ExecuteAsync(query, cancellationToken) > 0;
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
                var commentIds = (await context.Query(commentIdsQuery, cancellationToken)
                    .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<Guid>(sql, parameters, transaction))).ToArray();
                if (commentIds.Length > 0)
                {
                    await images.DeleteAttachmentsAsync(
                        context, AttachmentType.Comment, commentIds, cancellationToken);
                    var deleteCommentLikes = database.Build(builder =>
                        builder.CreateDelete<CommentLikeRow>()
                            .Where(row => row.CommentId, WhereOperator.In, commentIds));
                    await context.ExecuteAsync(deleteCommentLikes, cancellationToken);
                }
                var deletePostLikes = database.Build(builder =>
                    builder.CreateDelete<PostLikeRow>()
                        .Where(row => row.PostId, WhereOperator.Equal, postId));
                await context.ExecuteAsync(deletePostLikes, cancellationToken);
                var deleteComments = database.Build(builder =>
                    builder.CreateDelete<CommentRow>()
                        .Where(row => row.PostId, WhereOperator.Equal, postId));
                await context.ExecuteAsync(deleteComments, cancellationToken);

                var deletePost = database.Build(builder =>
                    builder.CreateDelete<PostRow>()
                        .Where(row => row.Id, WhereOperator.Equal, postId));
                return await context.ExecuteAsync(deletePost, cancellationToken) > 0;
            },
            cancellationToken);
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
            await context.ExecuteAsync(deleteLikes, cancellationToken);
            var query = database.Build(builder =>
                builder.CreateDelete<CommentRow>()
                    .Where(row => row.Id, WhereOperator.Equal, commentId));
            return await context.ExecuteAsync(query, cancellationToken) > 0;
        }, cancellationToken);
    }

    internal sealed class AdminUserRow
    {
        public Guid Id { get; init; }
        public string? Email { get; init; }
        public string DisplayName { get; init; } = "";
        public string? RoleName { get; init; }
        public bool IsDisabled { get; init; }
    }

    [Table("user_roles")]
    private sealed class AdminRoleRow
    {
        [Column("user_id")]
        public Guid UserId { get; init; }

        [Column("role_name")]
        public string RoleName { get; init; } = "";
    }
}
