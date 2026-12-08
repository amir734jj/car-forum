using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("asp_net_user_roles")]
public sealed class UserRoleRow : IEntity
{
    [Column("id")]
    public Guid Id { get; set; }
    [Column("user_id")]
    public Guid UserId { get; set; }
    [Column("role_name")]
    public string RoleName { get; set; } = "";
}
