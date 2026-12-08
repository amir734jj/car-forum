using Models;
using Data;
using Data.Extensions;
using Npgsql;
using Logic.DependencyInjection;
using Shared;
using Logic.Interfaces;
using Models.Entities;
using SqlQueryBuilderAot.Enums;
using SqlQueryBuilderAot.Rendering.Plans;

namespace Logic.Services;

public sealed class ForumService(
    IDbConnectionFactory connectionFactory,
    IVehiclePhotoService vehiclePhotos,
    SqlQueryPipeline pipeline) : IForumService
{
    public async Task<IReadOnlyList<PostResponse>> GetPostsAsync(
        string? make, string? model, int? year, CancellationToken cancellationToken)
    {
        var query = pipeline.Build(builder =>
        {
            var select = builder.CreateSelect<PostRow>();
            if (!string.IsNullOrWhiteSpace(make))
            {
                select = select.Where(post => post.Make, WhereOperator.Equal, make);
            }

            if (!string.IsNullOrWhiteSpace(model))
            {
                select = select.Where(post => post.Model, WhereOperator.Equal, model);
            }

            if (year is not null)
            {
                select = select.Where(post => post.Year, WhereOperator.Equal, year.Value);
            }

            return select
                .OrderByDescending(post => post.CreatedAt)
                .Limit(50)
                .Select([post => post.Id]);
        });

        await using var connection = connectionFactory.CreateConnection();
        var ids = (await connection.QueryAsync<Guid>(
            query.Sql, query.ToDapperParameters(cancellationToken))).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var posts = new List<PostResponse>(ids.Count);
        foreach (var id in ids)
        {
            var post = await LoadPostAsync(connection, id, cancellationToken);
            if (post is not null)
            {
                posts.Add(post);
            }
        }
        return posts;
    }

    public async Task<PostDetailsResponse?> GetPostAsync(
        Guid id, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateConnection();
        var post = await LoadPostAsync(connection, id, cancellationToken);
        if (post is null)
        {
            return null;
        }

        var commentsQuery = pipeline.Build(builder => builder.CreateSelect<CommentRow>()
            .Select(row => row.Id, row => row.Body, row => row.AuthorId, row => row.CreatedAt)
            .Where(row => row.PostId, WhereOperator.Equal, id)
            .OrderBy(row => row.CreatedAt));
        var comments = (await connection.QueryAsync<CommentRow>(
            commentsQuery.Sql, commentsQuery.ToDapperParameters(cancellationToken))).ToList();
        foreach (var comment in comments)
        {
            comment.Author = await GetDisplayNameAsync(
                connection, comment.AuthorId, cancellationToken);
        }

        return new(post, comments.Select(comment => new CommentResponse(
            comment.Id, comment.Body, comment.Author, comment.CreatedAt)).ToList());
    }

    public async Task<PostResponse> CreatePostAsync(
        Guid userId, CreatePostRequest request, CancellationToken cancellationToken)
    {
        var vin = string.IsNullOrWhiteSpace(request.Vin)
            ? null
            : request.Vin.Trim().ToUpperInvariant();
        var photoUrl = vin is null
            ? null
            : await vehiclePhotos.GetFirstPhotoAsync(vin, cancellationToken);
        var id = Guid.NewGuid();

        await using var connection = connectionFactory.CreateConnection();
        var query = pipeline.Build(builder => builder.CreateInsert<PostRow>()
            .Value(row => row.Id, id)
            .Value(row => row.Make, request.Make.Trim())
            .Value(row => row.Model, request.Model.Trim())
            .Value(row => row.Year, request.Year)
            .Value(row => row.Vin, vin)
            .Value(row => row.Title, request.Title.Trim())
            .Value(row => row.Body, request.Body.Trim())
            .Value(row => row.PhotoUrl, photoUrl)
            .Value(row => row.AuthorId, userId)
            .Value(row => row.CreatedAt, DateTimeOffset.UtcNow));
        await query.ExecuteAsync(connection, cancellationToken);

        return (await GetPostAsync(id, cancellationToken))!.Post;
    }

    public async Task<CommentResponse?> AddCommentAsync(
        Guid postId, Guid userId, CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        var existsQuery = pipeline.Build(builder => builder.CreateSelect<PostRow>()
            .Select([row => row.Id])
            .Where(row => row.Id, WhereOperator.Equal, postId)
            .Limit(1));
        var exists = await connection.QuerySingleOrDefaultAsync<Guid?>(
            existsQuery.Sql, existsQuery.ToDapperParameters(cancellationToken));
        if (exists is null)
        {
            return null;
        }

        var id = Guid.NewGuid();
        var insert = pipeline.Build(builder => builder.CreateInsert<CommentRow>()
            .Value(row => row.Id, id)
            .Value(row => row.PostId, postId)
            .Value(row => row.AuthorId, userId)
            .Value(row => row.Body, request.Body.Trim())
            .Value(row => row.CreatedAt, DateTimeOffset.UtcNow)
            .Returning(row => row.Id, row => row.Body, row => row.AuthorId, row => row.CreatedAt));
        var comment = await connection.QuerySingleAsync<CommentRow>(
            insert.Sql, insert.ToDapperParameters(cancellationToken));
        comment.Author = await GetDisplayNameAsync(
            connection, comment.AuthorId, cancellationToken);
        return new(comment.Id, comment.Body, comment.Author, comment.CreatedAt);
    }

    private async Task<PostResponse?> LoadPostAsync(
        NpgsqlConnection connection, Guid id, CancellationToken cancellationToken)
    {
        var query = pipeline.Build(builder => builder.CreateSelect<PostRow>()
            .SelectAll()
            .Where(row => row.Id, WhereOperator.Equal, id));
        var row = await connection.QuerySingleOrDefaultAsync<PostRow>(
            query.Sql, query.ToDapperParameters(cancellationToken));
        if (row is null)
        {
            return null;
        }

        row.Author = await GetDisplayNameAsync(
            connection, row.AuthorId, cancellationToken);
        var comments = pipeline.Build(builder => builder.CreateSelect<CommentRow>()
            .Select([comment => comment.Id])
            .Where(comment => comment.PostId, WhereOperator.Equal, row.Id));
        row.CommentCount = (await connection.QueryAsync<Guid>(
            comments.Sql, comments.ToDapperParameters(cancellationToken))).Count();
        return Map(row);
    }

    private async Task<string> GetDisplayNameAsync(
        NpgsqlConnection connection, Guid userId, CancellationToken cancellationToken)
    {
        var query = pipeline.Build(builder => builder.CreateSelect<UserRow>()
            .Select([row => row.DisplayName])
            .Where(row => row.Id, WhereOperator.Equal, userId));
        return await connection.QuerySingleAsync<string>(
            query.Sql, query.ToDapperParameters(cancellationToken));
    }

    private static PostResponse Map(PostRow row) =>
        new(row.Id, row.Make, row.Model, row.Year, row.Vin, row.Title, row.Body,
            row.PhotoUrl, row.Author, row.CreatedAt, row.CommentCount);
}
