using System.ComponentModel.DataAnnotations.Schema;

namespace Data.Projections;

public sealed class AttachmentReadRow
{
    [UseColumnAttribute, Column("target_id")]
    public Guid TargetId { get; init; }

    [UseColumnAttribute, Column("object_key")]
    public string ObjectKey { get; init; } = "";
}