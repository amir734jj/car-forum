using System.ComponentModel.DataAnnotations.Schema;
using Data;
using Data.Extensions;
using Logic.DependencyInjection;
using Models;
using Shared;
using Logic.Interfaces;
using Models.Entities;
using SqlQueryBuilderAot.Enums;
using SqlQueryBuilderAot.Rendering.Plans;

namespace Logic.Services;

public sealed class AdminService(
    DatabaseContext database,
    IImageService images,
    SqlQueryPipeline pipeline) : IAdminService, IApplicationScoped
{
    public async Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(
        CancellationToken cancellationToken)
    {
        var usersQuery = pipeline.Build(builder => builder.CreateSelect<UserRow>()
            .Select(
                user => user.Id,
                user => user.Email,
                user => user.DisplayName)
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

        var users = (await database.ExecuteAsync(usersQuery,
            (connection, transaction) => connection.QueryAsync<AdminUserRow>(
                usersQuery.Sql, usersQuery.ToDapperParameters(cancellationToken), transaction),
            cancellationToken)).ToList();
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
                    StringComparison.Ordinal)));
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
                var existsQuery = pipeline.Build(builder =>
                    builder.CreateSelect<UserRow>()
                        .Select([row => row.Id])
                        .Where(row => row.Id, WhereOperator.Equal, userId)
                        .Limit(1));
                var exists = await context.ExecuteAsync(existsQuery,
                    (connection, transaction) => connection.QuerySingleOrDefaultAsync<Guid?>(
                        existsQuery.Sql, existsQuery.ToDapperParameters(cancellationToken), transaction),
                    cancellationToken);
                if (exists is null)
                {
                    return false;
                }

                var removeRole = pipeline.Build(builder =>
                    builder.CreateDelete<UserRoleRow>()
                        .Where(row => row.UserId, WhereOperator.Equal, userId)
                        .AndWhere(
                            row => row.RoleName,
                            WhereOperator.In,
                            new[] { RoleNames.Admin, RoleNames.User }));
                await context.ExecuteAsync(removeRole, cancellationToken);
                var addRole = pipeline.Build(builder =>
                    builder.CreateInsert<UserRoleRow>()
                        .Value(row => row.Id, Guid.NewGuid())
                        .Value(row => row.UserId, userId)
                        .Value(
                            row => row.RoleName,
                            isAdmin ? RoleNames.Admin : RoleNames.User));
                await context.ExecuteAsync(addRole, cancellationToken);

                return true;
            },
            cancellationToken);
    }

    public async Task<bool> DeletePostAsync(
        Guid postId, CancellationToken cancellationToken)
    {
        return await database.ExecuteInTransactionAsync(
            async context =>
            {
                await images.ScheduleDeletionAsync(context, postId, null, cancellationToken);
                var commentIdsQuery = pipeline.Build(builder =>
                    builder.CreateSelect<CommentRow>()
                        .Select([row => row.Id])
                        .Where(row => row.PostId, WhereOperator.Equal, postId));
                var commentIds = (await context.ExecuteAsync(commentIdsQuery,
                    (connection, transaction) => connection.QueryAsync<Guid>(
                        commentIdsQuery.Sql,
                        commentIdsQuery.ToDapperParameters(cancellationToken),
                        transaction),
                    cancellationToken)).ToArray();
                if (commentIds.Length > 0)
                {
                    var deleteCommentLikes = pipeline.Build(builder =>
                        builder.CreateDelete<CommentLikeRow>()
                            .Where(row => row.CommentId, WhereOperator.In, commentIds));
                    await context.ExecuteAsync(deleteCommentLikes, cancellationToken);
                }
                var deletePostLikes = pipeline.Build(builder =>
                    builder.CreateDelete<PostLikeRow>()
                        .Where(row => row.PostId, WhereOperator.Equal, postId));
                await context.ExecuteAsync(deletePostLikes, cancellationToken);
                var deleteComments = pipeline.Build(builder =>
                    builder.CreateDelete<CommentRow>()
                        .Where(row => row.PostId, WhereOperator.Equal, postId));
                await context.ExecuteAsync(deleteComments, cancellationToken);

                var deletePost = pipeline.Build(builder =>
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
            await images.ScheduleDeletionAsync(context, null, commentId, cancellationToken);
            var deleteLikes = pipeline.Build(builder =>
                builder.CreateDelete<CommentLikeRow>()
                    .Where(row => row.CommentId, WhereOperator.Equal, commentId));
            await context.ExecuteAsync(deleteLikes, cancellationToken);
            var query = pipeline.Build(builder =>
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
