using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

[Table("user_roles")]
public sealed class UserRoleRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("user_id")]
    public Guid UserId { get; set; }

    [UseColumnAttribute, Column("role_name")]
    public string RoleName { get; set; } = "";
}
