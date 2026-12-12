using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

[Table("garage_cars")]
public sealed class GarageCarRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("user_id")]
    public Guid UserId { get; set; }

    [UseColumnAttribute, Column("make")]
    public string Make { get; set; } = "";

    [UseColumnAttribute, Column("model")]
    public string Model { get; set; } = "";

    [UseColumnAttribute, Column("year")]
    public int Year { get; set; }

    [UseColumnAttribute, Column("photo_url")]
    public string? PhotoUrl { get; set; }

    [UseColumnAttribute, Column("custom_photo_object_key")]
    public string? CustomPhotoObjectKey { get; set; }

    [UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
