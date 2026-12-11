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

        var ids = (await database.ExecuteAsync(query, command => command.Connection.QueryAsync<Guid>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.GetPostsAsync")).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        return await LoadPostsAsync(ids, currentUserId, cancellationToken);
    }

    public async Task<PostDetailsResponse?> GetPostAsync(
        Guid id, Guid? currentUserId, CancellationToken cancellationToken)
    {
        var post = await LoadPostAsync(id, currentUserId, cancellationToken);
        if (post is null)
        {
            return null;
        }

        var commentsQuery = database.Build(builder =>
        {
            var select = builder.CreateSelect<CommentRow>()
                .Join<UserRow>(JoinType.Inner, (comment, user) => comment.AuthorId == user.Id)
                .Select(comment => comment.Id, comment => comment.Body,
                    comment => comment.AuthorId, comment => comment.CreatedAt)
                .Select<UserRow>(user => user.DisplayName, user => user.AvatarObjectKey)
                .SelectSubquery<CommentLikeRow>(
                    likes => likes.Select(AggregateFunction.Count),
                    "like_count",
                    (comment, like) => comment.Id == like.CommentId);

            if (currentUserId is not null)
            {
                select = select.SelectSubquery<CommentLikeRow>(
                    likes => likes
                        .Select(AggregateFunction.Count)
                        .Where(like => like.UserId, WhereOperator.Equal, currentUserId.Value),
                    "like_count_by_current_user",
                    (comment, like) => comment.Id == like.CommentId);
            }

            return select
                .Where(row => row.PostId, WhereOperator.Equal, id)
                .OrderBy(row => row.CreatedAt);
        });
        var comments = (await database.ExecuteAsync(commentsQuery, command => command.Connection.QueryAsync<CommentReadRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.GetPostAsync")).ToList();
        var commentImages = await images.GetManyAsync(
            AttachmentType.Comment, comments.Select(comment => comment.Id).ToArray(), cancellationToken);
        var responses = comments.Select(comment =>
            new CommentResponse(
                comment.Id,
                comment.Body,
                comment.AuthorId,
                comment.DisplayName,
                AvatarUrls.ForUser(comment.AuthorId, comment.AvatarObjectKey),
                comment.CreatedAt,
                comment.LikeCount,
                comment.LikeCountByCurrentUser > 0)
            {
                Images = commentImages.GetValueOrDefault(comment.Id, [])
            }).ToArray();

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
        await database.ExecuteInTransactionAsync<object?>(async context =>
        {
            await context.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.CreatePostAsync");
            await images.AttachAsync(
                context, userId, AttachmentType.Post, id, request.ImageKeys, cancellationToken);
            return null;
        }, cancellationToken, name: "ForumService.CreatePostAsync");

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
        var exists = await database.ExecuteAsync(existsQuery, command => command.Connection.QuerySingleOrDefaultAsync<Guid?>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.AddCommentAsync");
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
            var result = await context.ExecuteAsync(insert, command => command.Connection.QuerySingleAsync<CommentRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.AddCommentAsync");
            await images.AttachAsync(
                context, userId, AttachmentType.Comment, id, request.ImageKeys, cancellationToken);
            return result;
        }, cancellationToken, name: "ForumService.AddCommentAsync");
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
        => (await LoadPostsAsync([id], currentUserId, cancellationToken)).FirstOrDefault();

    private async Task<IReadOnlyList<PostResponse>> LoadPostsAsync(
        IReadOnlyCollection<Guid> ids,
        Guid? currentUserId,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var query = database.Build(builder =>
        {
            var select = builder.CreateSelect<PostRow>()
                .Join<UserRow>(JoinType.Inner, (post, user) => post.AuthorId == user.Id)
                .Select(
                    post => post.Id,
                    post => post.Make,
                    post => post.Model,
                    post => post.Year,
                    post => post.Vin,
                    post => post.Title,
                    post => post.Body,
                    post => post.PhotoUrl,
                    post => post.AuthorId,
                    post => post.CreatedAt)
                .Select<UserRow>(user => user.DisplayName, user => user.AvatarObjectKey)
                .SelectSubquery<CommentRow>(
                    comments => comments.Select(AggregateFunction.Count),
                    "comment_count",
                    (post, comment) => post.Id == comment.PostId)
                .SelectSubquery<PostLikeRow>(
                    likes => likes.Select(AggregateFunction.Count),
                    "like_count",
                    (post, like) => post.Id == like.PostId);

            if (currentUserId is not null)
            {
                select = select.SelectSubquery<PostLikeRow>(
                    likes => likes
                        .Select(AggregateFunction.Count)
                        .Where(like => like.UserId, WhereOperator.Equal, currentUserId.Value),
                    "like_count_by_current_user",
                    (post, like) => post.Id == like.PostId);
            }

            return select.Where(row => row.Id, WhereOperator.In, ids);
        });
        var rows = (await database.ExecuteAsync(query, command => command.Connection.QueryAsync<PostReadRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.LoadPostsAsync")).ToList();
        var byId = rows.ToDictionary(row => row.Id);
        var postImages = await images.GetManyAsync(AttachmentType.Post, ids, cancellationToken);
        var posts = new List<PostResponse>(rows.Count);
        foreach (var id in ids)
        {
            if (!byId.TryGetValue(id, out var row))
            {
                continue;
            }

            posts.Add(Map(row) with
            {
                Images = postImages.GetValueOrDefault(id, [])
            });
        }

        return posts;
    }

    private async Task<UserRow> GetAuthorAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<UserRow>()
            .Select(row => row.DisplayName, row => row.AvatarObjectKey)
            .Where(row => row.Id, WhereOperator.Equal, userId));
        return await database.ExecuteAsync(query, command => command.Connection.QuerySingleAsync<UserRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.GetAuthorAsync");
    }

    private async Task<int> GetPostLikeCountAsync(
        Guid postId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<PostLikeRow>()
            .Select(AggregateFunction.Count)
            .Where(row => row.PostId, WhereOperator.Equal, postId));
        return checked((int)await database.ExecuteAsync(query, command => command.Connection.QuerySingleAsync<long>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.GetPostLikeCountAsync"));
    }

    private async Task<bool> HasPostLikeAsync(
        Guid postId, Guid userId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<PostLikeRow>()
            .Select([row => row.Id])
            .Where(row => row.PostId, WhereOperator.Equal, postId)
            .AndWhere(row => row.UserId, WhereOperator.Equal, userId)
            .Limit(1));
        return await database.ExecuteAsync(query, command => command.Connection.QuerySingleOrDefaultAsync<Guid?>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.HasPostLikeAsync") is not null;
    }

    private async Task<int> GetCommentLikeCountAsync(
        Guid commentId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<CommentLikeRow>()
            .Select(AggregateFunction.Count)
            .Where(row => row.CommentId, WhereOperator.Equal, commentId));
        return checked((int)await database.ExecuteAsync(query, command => command.Connection.QuerySingleAsync<long>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.GetCommentLikeCountAsync"));
    }

    private async Task<bool> HasCommentLikeAsync(
        Guid commentId, Guid userId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<CommentLikeRow>()
            .Select([row => row.Id])
            .Where(row => row.CommentId, WhereOperator.Equal, commentId)
            .AndWhere(row => row.UserId, WhereOperator.Equal, userId)
            .Limit(1));
        return await database.ExecuteAsync(query, command => command.Connection.QuerySingleOrDefaultAsync<Guid?>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.HasCommentLikeAsync") is not null;
    }

    private static PostResponse Map(PostReadRow row) =>
        new(row.Id, row.Make, row.Model, row.Year, row.Vin, row.Title, row.Body,
            row.PhotoUrl, row.AuthorId, row.DisplayName,
            AvatarUrls.ForUser(row.AuthorId, row.AvatarObjectKey),
            row.CreatedAt, row.CommentCount, row.LikeCount, row.LikeCountByCurrentUser > 0);

    public async Task<LikeResponse?> TogglePostLikeAsync(
        Guid postId, Guid userId, CancellationToken cancellationToken)
    {
        var postQuery = database.Build(builder => builder.CreateSelect<PostRow>()
            .Select(row => row.Id, row => row.AuthorId)
            .Where(row => row.Id, WhereOperator.Equal, postId)
            .Limit(1));
        var post = await database.ExecuteAsync(postQuery, command => command.Connection.QuerySingleOrDefaultAsync<PostRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.TogglePostLikeAsync");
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
                .AndWhere(row => row.UserId, WhereOperator.Equal, userId));
            await database.ExecuteAsync(delete, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.TogglePostLikeAsync");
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
            await database.ExecuteAsync(insert, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.TogglePostLikeAsync");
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
            .AndWhere(row => row.PostId, WhereOperator.Equal, postId)
            .Limit(1));
        var comment = await database.ExecuteAsync(commentQuery, command => command.Connection.QuerySingleOrDefaultAsync<CommentRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.ToggleCommentLikeAsync");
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
                .AndWhere(row => row.UserId, WhereOperator.Equal, userId));
            await database.ExecuteAsync(delete, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.ToggleCommentLikeAsync");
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
            await database.ExecuteAsync(insert, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.ToggleCommentLikeAsync");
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
        var ids = (await database.ExecuteAsync(query, command => command.Connection.QueryAsync<Guid>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "ForumService.GetPostsByAuthorAsync")).ToList();
        return await LoadPostsAsync(ids, currentUserId, cancellationToken);
    }

}
