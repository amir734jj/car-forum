using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

[Table("attachments")]
public sealed class AttachmentRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("object_key")]
    public string ObjectKey { get; set; } = "";

    [UseColumnAttribute, Column("target_type")]
    public AttachmentType TargetType { get; set; }

    [UseColumnAttribute, Column("target_id")]
    public Guid TargetId { get; set; }

    [UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
