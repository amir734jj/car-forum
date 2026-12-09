using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("images")]
public sealed class ImageRow : IEntity
{
    [Dapper.UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [Dapper.UseColumnAttribute, Column("owner_id")]
    public Guid OwnerId { get; set; }

    [Dapper.UseColumnAttribute, Column("object_key")]
    public string ObjectKey { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("post_id")]
    public Guid? PostId { get; set; }

    [Dapper.UseColumnAttribute, Column("comment_id")]
    public Guid? CommentId { get; set; }

    [Dapper.UseColumnAttribute, Column("expires_at")]
    public DateTimeOffset? ExpiresAt { get; set; }

    [Dapper.UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
