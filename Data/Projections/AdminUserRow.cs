using System.ComponentModel.DataAnnotations.Schema;

namespace Data.Projections;

public sealed class AdminUserRow
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; init; }

    [UseColumnAttribute, Column("email")]
    public string? Email { get; init; }

    [UseColumnAttribute, Column("display_name")]
    public string DisplayName { get; init; } = "";

    [UseColumnAttribute, Column("role_name")]
    public string? RoleName { get; init; }

    [UseColumnAttribute, Column("is_disabled")]
    public bool IsDisabled { get; init; }
}