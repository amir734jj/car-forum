using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("global_config")]
public sealed class GlobalConfigRow : IEntity
{
    [Column("id")]
    public Guid Id { get; set; }
    [Column("key")]
    public string Key { get; set; } = "";
    [Column("value")]
    public string Value { get; set; } = "";
    [Column("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }
}
