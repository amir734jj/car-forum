namespace Shared;

public static class ImageUploadLimits
{
    public const int MaxImages = 5;
    public const long MaxFileBytes = 5 * 1024 * 1024;
    public const string AcceptedTypes = "image/jpeg,image/png,image/gif,image/webp";
}
