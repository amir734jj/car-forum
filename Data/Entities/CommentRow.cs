using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

[Table("comments")]
public sealed class CommentRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("body")]
    public string Body { get; set; } = "";

    [UseColumnAttribute, Column("post_id")]
    public Guid PostId { get; set; }

    [UseColumnAttribute, Column("author_id")]
    public Guid AuthorId { get; set; }

    [NotMapped]
    public string Author { get; set; } = "";

    [UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
