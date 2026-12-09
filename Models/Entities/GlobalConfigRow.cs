using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("global_config")]
public sealed class GlobalConfigRow : IEntity
{
    [Dapper.UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [Dapper.UseColumnAttribute, Column("key")]
    public string Key { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("value")]
    public string Value { get; set; } = "";

    [Dapper.UseColumnAttribute, Column("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }
}
