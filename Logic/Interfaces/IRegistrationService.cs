using Models;
using Models.Entities;
using Shared;

namespace Logic.Interfaces;

public interface IRegistrationService
{
    Task<(ApplicationUser? User, string? Error)> RegisterAsync(
        RegisterRequest request, CancellationToken cancellationToken);
}
