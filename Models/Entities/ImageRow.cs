using System.ComponentModel.DataAnnotations.Schema;
using Dapper;
using Models.Interfaces;

namespace Models.Entities;

[Table("images")]
public sealed class ImageRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("owner_id")]
    public Guid OwnerId { get; set; }

    [UseColumnAttribute, Column("object_key")]
    public string ObjectKey { get; set; } = "";

    [UseColumnAttribute, Column("post_id")]
    public Guid? PostId { get; set; }

    [UseColumnAttribute, Column("comment_id")]
    public Guid? CommentId { get; set; }

    [UseColumnAttribute, Column("expires_at")]
    public DateTimeOffset? ExpiresAt { get; set; }

    [UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
