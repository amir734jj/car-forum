using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

[Table("roles")]
public sealed class RoleRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("name")]
    public string? Name { get; set; }

    [UseColumnAttribute, Column("normalized_name")]
    public string? NormalizedName { get; set; }

    [UseColumnAttribute, Column("concurrency_stamp")]
    public string? ConcurrencyStamp { get; set; }
}
