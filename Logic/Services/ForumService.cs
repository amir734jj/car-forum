using Models;
using Data;
using Logic.DependencyInjection;
using Shared;
using Logic.Interfaces;
using Models.Entities;
using SqlQueryBuilderAot.Enums;

namespace Logic.Services;

internal sealed class ForumService(
    DatabaseContext database,
    IImageService images) : IForumService
{
    public async Task<IReadOnlyList<PostResponse>> GetPostsAsync(
        string? make, string? model, int? year, Guid? currentUserId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder =>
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

        var ids = (await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<Guid>(sql, parameters, transaction))).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var posts = new List<PostResponse>(ids.Count);
        foreach (var id in ids)
        {
            var post = await LoadPostAsync(id, currentUserId, cancellationToken);
            if (post is not null)
            {
                posts.Add(post);
            }
        }
        return posts;
    }

    public async Task<PostDetailsResponse?> GetPostAsync(
        Guid id, Guid? currentUserId, CancellationToken cancellationToken)
    {
        var post = await LoadPostAsync(id, currentUserId, cancellationToken);
        if (post is null)
        {
            return null;
        }

        var commentsQuery = database.Build(builder => builder.CreateSelect<CommentRow>()
            .Select(row => row.Id, row => row.Body, row => row.AuthorId, row => row.CreatedAt)
            .Where(row => row.PostId, WhereOperator.Equal, id)
            .OrderBy(row => row.CreatedAt));
        var comments = (await database.Query(commentsQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<CommentRow>(sql, parameters, transaction))).ToList();
        var responses = new List<CommentResponse>(comments.Count);
        foreach (var comment in comments)
        {
            var author = await GetAuthorAsync(comment.AuthorId, cancellationToken);
            comment.Author = author.DisplayName;
            responses.Add(new(comment.Id, comment.Body, comment.AuthorId, comment.Author,
                AvatarUrls.ForUser(comment.AuthorId, author.AvatarObjectKey), comment.CreatedAt,
                await GetCommentLikeCountAsync(comment.Id, cancellationToken),
                currentUserId is not null && await HasCommentLikeAsync(comment.Id, currentUserId.Value, cancellationToken))
            {
                Images = await images.GetAsync(AttachmentType.Comment, comment.Id, cancellationToken)
            });
        }

        return new(post, responses);
    }

    public async Task<PostResponse> CreatePostAsync(
        Guid userId, CreatePostRequest request, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();

        var query = database.Build(builder => builder.CreateInsert<PostRow>()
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
            await images.AttachAsync(
                context, userId, AttachmentType.Post, id, request.ImageKeys, cancellationToken);
        }, cancellationToken);

        return (await GetPostAsync(id, userId, cancellationToken))!.Post;
    }

    public async Task<CommentResponse?> AddCommentAsync(
        Guid postId, Guid userId, CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var existsQuery = database.Build(builder => builder.CreateSelect<PostRow>()
            .Select([row => row.Id])
            .Where(row => row.Id, WhereOperator.Equal, postId)
            .Limit(1));
        var exists = await database.Query(existsQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<Guid?>(sql, parameters, transaction));
        if (exists is null)
        {
            return null;
        }

        var id = Guid.NewGuid();
        var insert = database.Build(builder => builder.CreateInsert<CommentRow>()
            .Value(row => row.Id, id)
            .Value(row => row.PostId, postId)
            .Value(row => row.AuthorId, userId)
            .Value(row => row.Body, request.Body.Trim())
            .Value(row => row.CreatedAt, DateTimeOffset.UtcNow)
            .Returning(row => row.Id, row => row.Body, row => row.AuthorId, row => row.CreatedAt));
        var comment = await database.ExecuteInTransactionAsync(async context =>
        {
            var result = await context.Query(insert, cancellationToken)
                .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleAsync<CommentRow>(sql, parameters, transaction));
            await images.AttachAsync(
                context, userId, AttachmentType.Comment, id, request.ImageKeys, cancellationToken);
            return result;
        }, cancellationToken);
        var author = await GetAuthorAsync(comment.AuthorId, cancellationToken);
        comment.Author = author.DisplayName;
        return new(comment.Id, comment.Body, comment.AuthorId, comment.Author,
            AvatarUrls.ForUser(comment.AuthorId, author.AvatarObjectKey),
            comment.CreatedAt, 0, false)
        {
            Images = await images.GetAsync(AttachmentType.Comment, id, cancellationToken)
        };
    }

    private async Task<PostResponse?> LoadPostAsync(
        Guid id, Guid? currentUserId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<PostRow>()
            .SelectAll()
            .Where(row => row.Id, WhereOperator.Equal, id));
        var row = await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<PostRow>(sql, parameters, transaction));
        if (row is null)
        {
            return null;
        }

        var author = await GetAuthorAsync(row.AuthorId, cancellationToken);
        row.Author = author.DisplayName;
        var comments = database.Build(builder => builder.CreateSelect<CommentRow>()
            .Select([comment => comment.Id])
            .Where(comment => comment.PostId, WhereOperator.Equal, row.Id));
        row.CommentCount = (await database.Query(comments, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<Guid>(sql, parameters, transaction))).Count();
        return Map(row, AvatarUrls.ForUser(row.AuthorId, author.AvatarObjectKey),
            await GetPostLikeCountAsync(id, cancellationToken),
            currentUserId is not null && await HasPostLikeAsync(id, currentUserId.Value, cancellationToken))
            with
        { Images = await images.GetAsync(AttachmentType.Post, id, cancellationToken) };
    }

    private async Task<UserRow> GetAuthorAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<UserRow>()
            .Select(row => row.DisplayName, row => row.AvatarObjectKey)
            .Where(row => row.Id, WhereOperator.Equal, userId));
        return await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) =>
                connection.QuerySingleAsync<UserRow>(sql, parameters, transaction));
    }

    private async Task<int> GetPostLikeCountAsync(
        Guid postId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<PostLikeRow>()
            .Select([row => row.Id])
            .Where(row => row.PostId, WhereOperator.Equal, postId));
        return (await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<Guid>(sql, parameters, transaction))).Count();
    }

    private async Task<bool> HasPostLikeAsync(
        Guid postId, Guid userId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<PostLikeRow>()
            .Select([row => row.Id])
            .Where(row => row.PostId, WhereOperator.Equal, postId)
            .Where(row => row.UserId, WhereOperator.Equal, userId)
            .Limit(1));
        return await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<Guid?>(sql, parameters, transaction)) is not null;
    }

    private async Task<int> GetCommentLikeCountAsync(
        Guid commentId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<CommentLikeRow>()
            .Select([row => row.Id])
            .Where(row => row.CommentId, WhereOperator.Equal, commentId));
        return (await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<Guid>(sql, parameters, transaction))).Count();
    }

    private async Task<bool> HasCommentLikeAsync(
        Guid commentId, Guid userId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<CommentLikeRow>()
            .Select([row => row.Id])
            .Where(row => row.CommentId, WhereOperator.Equal, commentId)
            .Where(row => row.UserId, WhereOperator.Equal, userId)
            .Limit(1));
        return await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<Guid?>(sql, parameters, transaction)) is not null;
    }

    private static PostResponse Map(
        PostRow row, string authorAvatarUrl, int likeCount, bool isLiked) =>
        new(row.Id, row.Make, row.Model, row.Year, row.Vin, row.Title, row.Body,
            row.PhotoUrl, row.AuthorId, row.Author, authorAvatarUrl,
            row.CreatedAt, row.CommentCount, likeCount, isLiked);

    public async Task<LikeResponse?> TogglePostLikeAsync(
        Guid postId, Guid userId, CancellationToken cancellationToken)
    {
        var postQuery = database.Build(builder => builder.CreateSelect<PostRow>()
            .Select(row => row.Id, row => row.AuthorId)
            .Where(row => row.Id, WhereOperator.Equal, postId)
            .Limit(1));
        var post = await database.Query(postQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<PostRow>(sql, parameters, transaction));
        if (post is null)
        {
            return null;
        }
        if (post.AuthorId == userId)
        {
            throw new InvalidOperationException("You cannot like your own post.");
        }

        var liked = await HasPostLikeAsync(postId, userId, cancellationToken);
        if (liked)
        {
            var delete = database.Build(builder => builder.CreateDelete<PostLikeRow>()
                .Where(row => row.PostId, WhereOperator.Equal, postId)
                .Where(row => row.UserId, WhereOperator.Equal, userId));
            await database.ExecuteAsync(delete, cancellationToken);
        }
        else
        {
            var insert = database.Build(builder => builder.CreateInsert<PostLikeRow>()
                .Value(row => row.Id, Guid.NewGuid())
                .Value(row => row.PostId, postId)
                .Value(row => row.UserId, userId)
                .Value(row => row.CreatedAt, DateTimeOffset.UtcNow)
                .OnConflict(row => row.PostId, row => row.UserId)
                .DoNothing());
            await database.ExecuteAsync(insert, cancellationToken);
        }

        liked = !liked;
        return new LikeResponse(liked, await GetPostLikeCountAsync(postId, cancellationToken));
    }

    public async Task<LikeResponse?> ToggleCommentLikeAsync(
        Guid postId, Guid commentId, Guid userId, CancellationToken cancellationToken)
    {
        var commentQuery = database.Build(builder => builder.CreateSelect<CommentRow>()
            .Select(row => row.Id, row => row.PostId, row => row.AuthorId)
            .Where(row => row.Id, WhereOperator.Equal, commentId)
            .Where(row => row.PostId, WhereOperator.Equal, postId)
            .Limit(1));
        var comment = await database.Query(commentQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<CommentRow>(sql, parameters, transaction));
        if (comment is null)
        {
            return null;
        }
        if (comment.AuthorId == userId)
        {
            throw new InvalidOperationException("You cannot like your own comment.");
        }

        var liked = await HasCommentLikeAsync(commentId, userId, cancellationToken);
        if (liked)
        {
            var delete = database.Build(builder => builder.CreateDelete<CommentLikeRow>()
                .Where(row => row.CommentId, WhereOperator.Equal, commentId)
                .Where(row => row.UserId, WhereOperator.Equal, userId));
            await database.ExecuteAsync(delete, cancellationToken);
        }
        else
        {
            var insert = database.Build(builder => builder.CreateInsert<CommentLikeRow>()
                .Value(row => row.Id, Guid.NewGuid())
                .Value(row => row.CommentId, commentId)
                .Value(row => row.UserId, userId)
                .Value(row => row.CreatedAt, DateTimeOffset.UtcNow)
                .OnConflict(row => row.CommentId, row => row.UserId)
                .DoNothing());
            await database.ExecuteAsync(insert, cancellationToken);
        }

        liked = !liked;
        return new LikeResponse(liked, await GetCommentLikeCountAsync(commentId, cancellationToken));
    }

    public async Task<IReadOnlyList<PostResponse>> GetPostsByAuthorAsync(
        Guid userId, Guid? currentUserId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<PostRow>()
            .Select([row => row.Id])
            .Where(row => row.AuthorId, WhereOperator.Equal, userId)
            .OrderByDescending(row => row.CreatedAt));
        var ids = (await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<Guid>(sql, parameters, transaction))).ToList();
        var posts = new List<PostResponse>(ids.Count);
        foreach (var id in ids)
        {
            var post = await LoadPostAsync(id, currentUserId, cancellationToken);
            if (post is not null)
            {
                posts.Add(post);
            }
        }
        return posts;
    }
}
