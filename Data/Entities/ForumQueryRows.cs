using System.ComponentModel.DataAnnotations.Schema;

namespace Data.Entities;

public sealed class PostReadRow
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; init; }

    [UseColumnAttribute, Column("make")]
    public string Make { get; init; } = "";

    [UseColumnAttribute, Column("model")]
    public string Model { get; init; } = "";

    [UseColumnAttribute, Column("year")]
    public int Year { get; init; }

    [UseColumnAttribute, Column("vin")]
    public string? Vin { get; init; }

    [UseColumnAttribute, Column("title")]
    public string Title { get; init; } = "";

    [UseColumnAttribute, Column("body")]
    public string Body { get; init; } = "";

    [UseColumnAttribute, Column("photo_url")]
    public string? PhotoUrl { get; init; }

    [UseColumnAttribute, Column("author_id")]
    public Guid AuthorId { get; init; }

    [UseColumnAttribute, Column("display_name")]
    public string DisplayName { get; init; } = "";

    [UseColumnAttribute, Column("avatar_object_key")]
    public string? AvatarObjectKey { get; init; }

    [UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; init; }

    [UseColumnAttribute, Column("comment_count")]
    public int CommentCount { get; init; }

    [UseColumnAttribute, Column("like_count")]
    public int LikeCount { get; init; }

    [UseColumnAttribute, Column("like_count_by_current_user")]
    public int LikeCountByCurrentUser { get; init; }
}

public sealed class CommentReadRow
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; init; }

    [UseColumnAttribute, Column("body")]
    public string Body { get; init; } = "";

    [UseColumnAttribute, Column("author_id")]
    public Guid AuthorId { get; init; }

    [UseColumnAttribute, Column("display_name")]
    public string DisplayName { get; init; } = "";

    [UseColumnAttribute, Column("avatar_object_key")]
    public string? AvatarObjectKey { get; init; }

    [UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; init; }

    [UseColumnAttribute, Column("like_count")]
    public int LikeCount { get; init; }

    [UseColumnAttribute, Column("like_count_by_current_user")]
    public int LikeCountByCurrentUser { get; init; }
}
