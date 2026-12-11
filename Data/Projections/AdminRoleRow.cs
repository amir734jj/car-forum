using System.ComponentModel.DataAnnotations.Schema;

namespace Data.Projections;

[Table("user_roles")]
public sealed class AdminRoleRow
{
    [Column("user_id")]
    public Guid UserId { get; init; }

    [Column("role_name")]
    public string RoleName { get; init; } = "";
}