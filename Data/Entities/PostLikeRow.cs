using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

[Table("post_likes")]
public sealed class PostLikeRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("post_id")]
    public Guid PostId { get; set; }

    [UseColumnAttribute, Column("user_id")]
    public Guid UserId { get; set; }

    [UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
