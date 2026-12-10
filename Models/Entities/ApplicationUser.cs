using Microsoft.AspNetCore.Identity;
using Models.Interfaces;

namespace Models.Entities;

public sealed class ApplicationUser : IdentityUser<Guid>, IEntity
{
    public string DisplayName { get; set; } = "";
    public string? Bio { get; set; }
    public bool IsDisabled { get; set; }
    public string? AvatarObjectKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
