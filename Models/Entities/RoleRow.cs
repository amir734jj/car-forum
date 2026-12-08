using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("asp_net_roles")]
public sealed class RoleRow : IEntity
{
    [Column("id")]
    public Guid Id { get; set; }
    [Column("name")]
    public string? Name { get; set; }
    [Column("normalized_name")]
    public string? NormalizedName { get; set; }
    [Column("concurrency_stamp")]
    public string? ConcurrencyStamp { get; set; }
}
