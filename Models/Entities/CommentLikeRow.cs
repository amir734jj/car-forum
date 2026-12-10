using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("comment_likes")]
public sealed class CommentLikeRow : IEntity
{
    [Dapper.UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [Dapper.UseColumnAttribute, Column("comment_id")]
    public Guid CommentId { get; set; }

    [Dapper.UseColumnAttribute, Column("user_id")]
    public Guid UserId { get; set; }

    [Dapper.UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
