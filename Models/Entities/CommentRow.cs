using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("comments")]
public sealed class CommentRow : IEntity
{
    [Dapper.UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [Dapper.UseColumnAttribute, Column("body")]
    public string Body { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("post_id")]
    public Guid PostId { get; set; }

    [Dapper.UseColumnAttribute, Column("author_id")]
    public Guid AuthorId { get; set; }

    [NotMapped]
    public string Author { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
