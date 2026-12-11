using System.ComponentModel.DataAnnotations.Schema;

namespace Data.Projections;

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