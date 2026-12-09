using Models;
using Data;
using Data.Extensions;
using Logic.DependencyInjection;
using Shared;
using Logic.Interfaces;
using Models.Entities;
using SqlQueryBuilderAot.Enums;
using SqlQueryBuilderAot.Rendering.Plans;

namespace Logic.Services;

public sealed class ForumService(
    DatabaseContext database,
    IImageService images,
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

        var ids = (await database.ExecuteAsync(query,
            (connection, transaction) => connection.QueryAsync<Guid>(
                query.Sql, query.ToDapperParameters(cancellationToken), transaction),
            cancellationToken)).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var posts = new List<PostResponse>(ids.Count);
        foreach (var id in ids)
        {
            var post = await LoadPostAsync(id, cancellationToken);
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
        var post = await LoadPostAsync(id, cancellationToken);
        if (post is null)
        {
            return null;
        }

        var commentsQuery = pipeline.Build(builder => builder.CreateSelect<CommentRow>()
            .Select(row => row.Id, row => row.Body, row => row.AuthorId, row => row.CreatedAt)
            .Where(row => row.PostId, WhereOperator.Equal, id)
            .OrderBy(row => row.CreatedAt));
        var comments = (await database.ExecuteAsync(commentsQuery,
            (connection, transaction) => connection.QueryAsync<CommentRow>(
                commentsQuery.Sql, commentsQuery.ToDapperParameters(cancellationToken), transaction),
            cancellationToken)).ToList();
        var responses = new List<CommentResponse>(comments.Count);
        foreach (var comment in comments)
        {
            comment.Author = await GetDisplayNameAsync(comment.AuthorId, cancellationToken);
            responses.Add(new(comment.Id, comment.Body, comment.AuthorId, comment.Author,
                UserProfileService.AvatarUrl(comment.AuthorId), comment.CreatedAt)
            {
                Images = await images.GetAsync(id, comment.Id, cancellationToken)
            });
        }

        return new(post, responses);
    }

    public async Task<PostResponse> CreatePostAsync(
        Guid userId, CreatePostRequest request, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();

        var query = pipeline.Build(builder => builder.CreateInsert<PostRow>()
            .Value(row => row.Id, id)
            .Value(row => row.Make, request.Make.Trim())
            .Value(row => row.Model, request.Model.Trim())
            .Value(row => row.Year, request.Year)
            .Value(row => row.Title, request.Title.Trim())
            .Value(row => row.Body, request.Body.Trim())
            .Value(row => row.PhotoUrl,
                $"/api/car-photos?make={Uri.EscapeDataString(request.Make.Trim())}" +
                $"&model={Uri.EscapeDataString(request.Model.Trim())}&year={request.Year}")
            .Value(row => row.AuthorId, userId)
            .Value(row => row.CreatedAt, DateTimeOffset.UtcNow));
        await database.ExecuteInTransactionAsync(async context =>
        {
            await context.ExecuteAsync(query, cancellationToken);
            await images.AttachAsync(context, userId, id, null, request.ImageIds, cancellationToken);
        }, cancellationToken);

        return (await GetPostAsync(id, cancellationToken))!.Post;
    }

    public async Task<CommentResponse?> AddCommentAsync(
        Guid postId, Guid userId, CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var existsQuery = pipeline.Build(builder => builder.CreateSelect<PostRow>()
            .Select([row => row.Id])
            .Where(row => row.Id, WhereOperator.Equal, postId)
            .Limit(1));
        var exists = await database.ExecuteAsync(existsQuery,
            (connection, transaction) => connection.QuerySingleOrDefaultAsync<Guid?>(
                existsQuery.Sql, existsQuery.ToDapperParameters(cancellationToken), transaction),
            cancellationToken);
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
        var comment = await database.ExecuteInTransactionAsync(async context =>
        {
            var result = await context.ExecuteAsync(insert,
                (connection, transaction) => connection.QuerySingleAsync<CommentRow>(
                    insert.Sql, insert.ToDapperParameters(cancellationToken), transaction),
                cancellationToken);
            await images.AttachAsync(context, userId, postId, id, request.ImageIds, cancellationToken);
            return result;
        }, cancellationToken);
        comment.Author = await GetDisplayNameAsync(comment.AuthorId, cancellationToken);
        return new(comment.Id, comment.Body, comment.AuthorId, comment.Author,
            UserProfileService.AvatarUrl(comment.AuthorId), comment.CreatedAt)
        {
            Images = await images.GetAsync(postId, id, cancellationToken)
        };
    }

    private async Task<PostResponse?> LoadPostAsync(
        Guid id, CancellationToken cancellationToken)
    {
        var query = pipeline.Build(builder => builder.CreateSelect<PostRow>()
            .SelectAll()
            .Where(row => row.Id, WhereOperator.Equal, id));
        var row = await database.ExecuteAsync(query,
            (connection, transaction) => connection.QuerySingleOrDefaultAsync<PostRow>(
                query.Sql, query.ToDapperParameters(cancellationToken), transaction),
            cancellationToken);
        if (row is null)
        {
            return null;
        }

        row.Author = await GetDisplayNameAsync(row.AuthorId, cancellationToken);
        var comments = pipeline.Build(builder => builder.CreateSelect<CommentRow>()
            .Select([comment => comment.Id])
            .Where(comment => comment.PostId, WhereOperator.Equal, row.Id));
        row.CommentCount = (await database.ExecuteAsync(comments,
            (connection, transaction) => connection.QueryAsync<Guid>(
                comments.Sql, comments.ToDapperParameters(cancellationToken), transaction),
            cancellationToken)).Count();
        return Map(row) with { Images = await images.GetAsync(id, null, cancellationToken) };
    }

    private async Task<string> GetDisplayNameAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var query = pipeline.Build(builder => builder.CreateSelect<UserRow>()
            .Select([row => row.DisplayName])
            .Where(row => row.Id, WhereOperator.Equal, userId));
        return await database.ExecuteAsync(query,
            (connection, transaction) => connection.QuerySingleAsync<string>(
                query.Sql, query.ToDapperParameters(cancellationToken), transaction),
            cancellationToken);
    }

    private static PostResponse Map(PostRow row) =>
        new(row.Id, row.Make, row.Model, row.Year, row.Vin, row.Title, row.Body,
            row.PhotoUrl, row.AuthorId, row.Author, UserProfileService.AvatarUrl(row.AuthorId),
            row.CreatedAt, row.CommentCount);

    public async Task<IReadOnlyList<PostResponse>> GetPostsByAuthorAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var query = pipeline.Build(builder => builder.CreateSelect<PostRow>()
            .Select([row => row.Id])
            .Where(row => row.AuthorId, WhereOperator.Equal, userId)
            .OrderByDescending(row => row.CreatedAt));
        var ids = (await database.ExecuteAsync(query,
            (connection, transaction) => connection.QueryAsync<Guid>(
                query.Sql, query.ToDapperParameters(cancellationToken), transaction),
            cancellationToken)).ToList();
        var posts = new List<PostResponse>(ids.Count);
        foreach (var id in ids)
        {
            var post = await LoadPostAsync(id, cancellationToken);
            if (post is not null)
            {
                posts.Add(post);
            }
        }
        return posts;
    }
}
