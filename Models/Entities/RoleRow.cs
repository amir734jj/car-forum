using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("asp_net_roles")]
public sealed class RoleRow : IEntity
{
    [Dapper.UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }
    [Dapper.UseColumnAttribute, Column("name")]
    public string? Name { get; set; }
    [Dapper.UseColumnAttribute, Column("normalized_name")]
    public string? NormalizedName { get; set; }
    [Dapper.UseColumnAttribute, Column("concurrency_stamp")]
    public string? ConcurrencyStamp { get; set; }
}
