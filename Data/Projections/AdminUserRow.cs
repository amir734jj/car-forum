namespace Data.Projections;

public sealed class AdminUserRow
{
    public Guid Id { get; init; }
    public string? Email { get; init; }
    public string DisplayName { get; init; } = "";
    public string? RoleName { get; init; }
    public bool IsDisabled { get; init; }
}