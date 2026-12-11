using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Models.Entities;

namespace Logic.Services;

internal sealed class JwtTokenService(
    IConfiguration configuration,
    UserManager<ApplicationUser> userManager) : IJwtTokenService
{
    public const string SecurityStampClaimType = IJwtTokenService.SecurityStampClaimType;

    public async Task<string> CreateTokenAsync(
        ApplicationUser user, CancellationToken cancellationToken,
        Guid? viewAsAdminId = null,
        string? viewAsAdminSecurityStamp = null)
    {
        var secret = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is required.");
        var issuer = configuration["Jwt:Issuer"] ?? "CarForum";
        var audience = configuration["Jwt:Audience"] ?? "CarForum.UI";
        var minutes = int.TryParse(configuration["Jwt:ExpirationMinutes"], out var parsed)
            ? parsed
            : 60;
        var roles = await userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Email, user.Email ?? ""),
            new(SecurityStampClaimType, user.SecurityStamp ?? "")
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        if (viewAsAdminId is not null)
        {
            claims.Add(new Claim(IJwtTokenService.ViewAsAdminClaimType,
                viewAsAdminId.Value.ToString()));
            if (!string.IsNullOrWhiteSpace(viewAsAdminSecurityStamp))
            {
                claims.Add(new Claim(
                    IJwtTokenService.ViewAsAdminSecurityStampClaimType,
                    viewAsAdminSecurityStamp));
            }
        }

        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: DateTime.UtcNow.AddMinutes(minutes),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
