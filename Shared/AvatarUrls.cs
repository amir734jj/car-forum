using System.Security.Cryptography;
using System.Text;

namespace Shared;

public static class AvatarUrls
{
    public static string ForUser(Guid userId, string? avatarObjectKey)
    {
        var version = string.IsNullOrWhiteSpace(avatarObjectKey)
            ? null
            : Convert.ToHexStringLower(
                SHA256.HashData(Encoding.UTF8.GetBytes(avatarObjectKey)))[..12];

        return AppUrls.UserAvatar(userId, version);
    }
}
