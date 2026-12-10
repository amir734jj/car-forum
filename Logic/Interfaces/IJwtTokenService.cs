using Models;
using Models.Entities;

namespace Logic.Interfaces;

public interface IJwtTokenService
{
    public const string SecurityStampClaimType = "security_stamp";

    Task<string> CreateTokenAsync(
        ApplicationUser user, CancellationToken cancellationToken);
}
