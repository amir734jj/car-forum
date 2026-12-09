using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("post_likes")]
public sealed class PostLikeRow : IEntity
{
    [Dapper.UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [Dapper.UseColumnAttribute, Column("post_id")]
    public Guid PostId { get; set; }

    [Dapper.UseColumnAttribute, Column("user_id")]
    public Guid UserId { get; set; }

    [Dapper.UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
