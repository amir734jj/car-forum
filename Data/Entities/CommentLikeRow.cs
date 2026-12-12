using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

[Table("comment_likes")]
public sealed class CommentLikeRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("comment_id")]
    public Guid CommentId { get; set; }

    [UseColumnAttribute, Column("user_id")]
    public Guid UserId { get; set; }

    [UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
