using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("posts")]
public sealed class PostRow : IEntity
{
    [Column("id")]
    public Guid Id { get; set; }
    [Column("make")]
    public string Make { get; set; } = "";
    [Column("model")]
    public string Model { get; set; } = "";
    [Column("year")]
    public int Year { get; set; }
    [Column("vin")]
    public string? Vin { get; set; }
    [Column("title")]
    public string Title { get; set; } = "";
    [Column("body")]
    public string Body { get; set; } = "";
    [Column("photo_url")]
    public string? PhotoUrl { get; set; }
    [Column("author_id")]
    public Guid AuthorId { get; set; }
    [NotMapped]
    public string Author { get; set; } = "";
    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
    [NotMapped]
    public int CommentCount { get; set; }
}
