using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

public enum AttachmentType
{
    Post = 1,
    Comment = 2
}

[Table("attachments")]
public sealed class AttachmentRow : IEntity
{
    [Dapper.UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [Dapper.UseColumnAttribute, Column("object_key")]
    public string ObjectKey { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("target_type")]
    public AttachmentType TargetType { get; set; }

    [Dapper.UseColumnAttribute, Column("target_id")]
    public Guid TargetId { get; set; }

    [Dapper.UseColumnAttribute, Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
