using Models;
using Models.Entities;

namespace Logic.Interfaces;

public interface IJwtTokenService
{
    Task<string> CreateTokenAsync(
        ApplicationUser user, CancellationToken cancellationToken);
}
