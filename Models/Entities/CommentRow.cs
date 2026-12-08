using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("comments")]
public sealed class CommentRow : IEntity
{
    [Column("id")]
    public Guid Id { get; set; }
    [Column("body")]
    public string Body { get; set; } = "";
    [Column("post_id")]
    public Guid PostId { get; set; }
    [Column("author_id")]
    public Guid AuthorId { get; set; }
    [NotMapped]
    public string Author { get; set; } = "";
    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
