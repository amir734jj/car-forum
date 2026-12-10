using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("posts")]
public sealed class PostRow : IEntity
{
    [Dapper.UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [Dapper.UseColumnAttribute, Column("make")]
    public string Make { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("model")]
    public string Model { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("year")]
    public int Year { get; set; }

    [Dapper.UseColumnAttribute, Column("vin")]
    public string? Vin { get; set; }

    [Dapper.UseColumnAttribute, Column("title")]
    public string Title { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("body")]
    public string Body { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("photo_url")]
    public string? PhotoUrl { get; set; }

    [Dapper.UseColumnAttribute, Column("author_id")]
    public Guid AuthorId { get; set; }

    [NotMapped]
    public string Author { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [NotMapped]
    public int CommentCount { get; set; }
}
