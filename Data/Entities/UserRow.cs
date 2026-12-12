using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

using Models.Entities;

[Table("users")]
public sealed class UserRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("user_name")]
    public string? UserName { get; set; }

    [UseColumnAttribute, Column("normalized_user_name")]
    public string? NormalizedUserName { get; set; }

    [UseColumnAttribute, Column("email")]
    public string? Email { get; set; }

    [UseColumnAttribute, Column("normalized_email")]
    public string? NormalizedEmail { get; set; }

    [UseColumnAttribute, Column("email_confirmed")]
    public bool EmailConfirmed { get; set; }

    [UseColumnAttribute, Column("password_hash")]
    public string? PasswordHash { get; set; }

    [UseColumnAttribute, Column("security_stamp")]
    public string? SecurityStamp { get; set; }

    [UseColumnAttribute, Column("concurrency_stamp")]
    public string? ConcurrencyStamp { get; set; }

    [UseColumnAttribute, Column("display_name")]
    public string DisplayName { get; set; } = "";

    [UseColumnAttribute, Column("bio")]
    public string? Bio { get; set; }

    [UseColumnAttribute, Column("is_disabled")]
    public bool IsDisabled { get; set; }

    [UseColumnAttribute, Column("avatar_object_key")]
    public string? AvatarObjectKey { get; set; }

    [UseColumnAttribute, Column("created_at")]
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
        Bio = Bio,
        IsDisabled = IsDisabled,
        AvatarObjectKey = AvatarObjectKey,
        CreatedAt = CreatedAt
    };
}
