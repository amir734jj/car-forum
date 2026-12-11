using System.ComponentModel.DataAnnotations.Schema;

namespace Data.Projections;

public sealed class GaragePhotoRow
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; init; }

    [UseColumnAttribute, Column("custom_photo_object_key")]
    public string? CustomPhotoObjectKey { get; init; }
}