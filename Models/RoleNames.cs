namespace Models;

public static class RoleNames
{
    public const string Admin = "ADMIN";
    public const string User = "USER";

    public static string Canonicalize(string roleName) =>
        roleName.Trim().ToUpperInvariant();
}
