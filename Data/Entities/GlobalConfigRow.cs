using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

[Table("global_config")]
public sealed class GlobalConfigRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("key")]
    public string Key { get; set; } = "";

    [UseColumnAttribute, Column("value")]
    public string Value { get; set; } = "";

    [UseColumnAttribute, Column("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }
}
