using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

[Table("posts")]
public sealed class PostRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("make")]
    public string Make { get; set; } = "";

    [UseColumnAttribute, Column("model")]
    public string Model { get; set; } = "";

    [UseColumnAttribute, Column("year")]
    public int Year { get; set; }

    [UseColumnAttribute, Column("vin")]
    public string? Vin { get; set; }

    [UseColumnAttribute, Column("title")]
    public string Title { get; set; } = "";

    [UseColumnAttribute, Column("body")]
    public string Body { get; set; } = "";

    [UseColumnAttribute, Column("photo_url")]
    public string? PhotoUrl { get; set; }

    [UseColumnAttribute, Column("author_id")]
    public Guid AuthorId { get; set; }

    [NotMapped]
    public string Author { get; set; } = "";

    [UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [NotMapped]
    public int CommentCount { get; set; }
}
