using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("garage_cars")]
public sealed class GarageCarRow : IEntity
{
    [Dapper.UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [Dapper.UseColumnAttribute, Column("user_id")]
    public Guid UserId { get; set; }

    [Dapper.UseColumnAttribute, Column("make")]
    public string Make { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("model")]
    public string Model { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("year")]
    public int Year { get; set; }

    [Dapper.UseColumnAttribute, Column("photo_url")]
    public string? PhotoUrl { get; set; }

    [Dapper.UseColumnAttribute, Column("custom_photo_object_key")]
    public string? CustomPhotoObjectKey { get; set; }

    [Dapper.UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
