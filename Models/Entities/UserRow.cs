using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("asp_net_users")]
public sealed class UserRow : IEntity
{
    [Column("id")]
    public Guid Id { get; set; }
    [Column("user_name")]
    public string? UserName { get; set; }
    [Column("normalized_user_name")]
    public string? NormalizedUserName { get; set; }
    [Column("email")]
    public string? Email { get; set; }
    [Column("normalized_email")]
    public string? NormalizedEmail { get; set; }
    [Column("email_confirmed")]
    public bool EmailConfirmed { get; set; }
    [Column("password_hash")]
    public string? PasswordHash { get; set; }
    [Column("security_stamp")]
    public string? SecurityStamp { get; set; }
    [Column("concurrency_stamp")]
    public string? ConcurrencyStamp { get; set; }
    [Column("display_name")]
    public string DisplayName { get; set; } = "";
    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    public ApplicationUser ToIdentityUser() => new()
    {
        Id = Id,
        UserName = UserName,
        NormalizedUserName = NormalizedUserName,
        Email = Email,
        NormalizedEmail = NormalizedEmail,
        EmailConfirmed = EmailConfirmed,
        PasswordHash = PasswordHash,
        SecurityStamp = SecurityStamp,
        ConcurrencyStamp = ConcurrencyStamp,
        DisplayName = DisplayName,
        CreatedAt = CreatedAt
    };
}
