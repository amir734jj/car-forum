using System.ComponentModel.DataAnnotations.Schema;

namespace Data.Entities;

public sealed class AttachmentReadRow
{
    [UseColumnAttribute, Column("target_id")]
    public Guid TargetId { get; init; }

    [UseColumnAttribute, Column("object_key")]
    public string ObjectKey { get; init; } = "";
}

public sealed class ProfileCommentRow
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; init; }

    [UseColumnAttribute, Column("post_id")]
    public Guid PostId { get; init; }

    [UseColumnAttribute, Column("title")]
    public string Title { get; init; } = "";

    [UseColumnAttribute, Column("body")]
    public string Body { get; init; } = "";

    [UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class TopGarageCarRow
{
    [UseColumnAttribute, Column("make")]
    public string Make { get; init; } = "";

    [UseColumnAttribute, Column("model")]
    public string Model { get; init; } = "";

    [UseColumnAttribute, Column("year")]
    public int Year { get; init; }

    [UseColumnAttribute, Column("photo_url")]
    public string? PhotoUrl { get; init; }

    [UseColumnAttribute, Column("owner_count")]
    public int OwnerCount { get; init; }
}

public sealed class TopDiscussionRow
{
    [UseColumnAttribute, Column("make")]
    public string Make { get; init; } = "";

    [UseColumnAttribute, Column("model")]
    public string Model { get; init; } = "";

    [UseColumnAttribute, Column("year")]
    public int Year { get; init; }

    [UseColumnAttribute, Column("discussion_count")]
    public int DiscussionCount { get; init; }
}

public sealed class AdminUserRow
{
    public Guid Id { get; init; }
    public string? Email { get; init; }
    public string DisplayName { get; init; } = "";
    public string? RoleName { get; init; }
    public bool IsDisabled { get; init; }
}

[Table("user_roles")]
public sealed class AdminRoleRow
{
    [Column("user_id")]
    public Guid UserId { get; init; }

    [Column("role_name")]
    public string RoleName { get; init; } = "";
}
