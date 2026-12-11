using Models.Entities;

namespace Logic.Interfaces;

public interface IJwtTokenService
{
    public const string SecurityStampClaimType = "security_stamp";
    public const string ViewAsAdminClaimType = "view_as_admin_id";
    public const string ViewAsAdminSecurityStampClaimType = "view_as_admin_security_stamp";

    Task<string> CreateTokenAsync(
        ApplicationUser user, CancellationToken cancellationToken,
        Guid? viewAsAdminId = null,
        string? viewAsAdminSecurityStamp = null);
}
