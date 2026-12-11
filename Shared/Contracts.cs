using System.ComponentModel.DataAnnotations;
using Shared.Attributes;

namespace Shared;

/// <summary>Credentials used to register a new forum account.</summary>
public sealed record RegisterRequest
{
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required, StringLength(100, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Use at least 8 characters with uppercase, lowercase, and a number.")]
    public required string Password { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public required string DisplayName { get; init; }
}

/// <summary>Credentials used to sign in.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required, StringLength(100)]
    public required string Password { get; init; }
}

/// <summary>Changes the signed-in user's display name and bio.</summary>
public sealed record UpdateProfileRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public required string DisplayName { get; init; }

    [StringLength(500)]
    public string Bio { get; init; } = "";
}

/// <summary>Changes the signed-in user's password.</summary>
public sealed record ChangePasswordRequest
{
    [Required, StringLength(100)]
    public required string CurrentPassword { get; init; }

    [Required, StringLength(100, MinimumLength = 8)]
    public required string NewPassword { get; init; }
}

/// <summary>The signed-in user's profile and avatar.</summary>
public sealed record UserResponse(
    Guid Id, string Email, string DisplayName, string Bio, string AvatarUrl, bool IsAdmin,
    bool IsViewingAs = false);

/// <summary>A signed-in user and bearer token returned by authentication endpoints.</summary>
public sealed record AuthResponse(UserResponse User, string AccessToken);

/// <summary>A target user's account and access token created for an administrator.</summary>
public sealed record ViewAsResponse(UserResponse User, string AccessToken);

/// <summary>Describes a registration failure.</summary>
public sealed record RegistrationErrorResponse(string? Error);

/// <summary>A make and model returned by the vehicle catalog.</summary>
public sealed record CarSearchResponse(int MakeId, string Make, int ModelId, string Model, int Year);

/// <summary>A vehicle make returned by the vehicle catalog.</summary>
public sealed record VehicleMakeResponse(int Id, string Name);

/// <summary>Payload for creating a forum post about a car.</summary>
public sealed record CreatePostRequest
{
    [Required, StringLength(100)]
    public required string Make { get; init; }

    [Required, StringLength(100)]
    public required string Model { get; init; }

    [CurrentYearRange]
    public required int Year { get; init; }

    [Required, StringLength(160, MinimumLength = 3)]
    public required string Title { get; init; }

    [Required, StringLength(10000, MinimumLength = 3)]
    public required string Body { get; init; }

    [Required, MaxArrayLength(ImageUploadLimits.MaxImages)]
    public string[] ImageKeys { get; init; } = [];
}

/// <summary>A post in the car forum.</summary>
public sealed record PostResponse(
    Guid Id,
    string Make,
    string Model,
    int Year,
    string? Vin,
    string Title,
    string Body,
    string? PhotoUrl,
    Guid AuthorId,
    string Author,
    string AuthorAvatarUrl,
    DateTimeOffset CreatedAt,
    int CommentCount,
    int LikeCount,
    bool IsLikedByCurrentUser)
{
    public IReadOnlyList<ImageResponse> Images { get; init; } = [];
}

/// <summary>An uploaded image with an application-proxied viewing URL.</summary>
public sealed record ImageResponse(string Key, string Url);

/// <summary>A post with its comments.</summary>
public sealed record PostDetailsResponse(PostResponse Post, IReadOnlyList<CommentResponse> Comments);

/// <summary>A comment belonging to a post.</summary>
public sealed record CommentResponse(
    Guid Id,
    string Body,
    Guid AuthorId,
    string Author,
    string AuthorAvatarUrl,
    DateTimeOffset CreatedAt,
    int LikeCount,
    bool IsLikedByCurrentUser)
{
    public IReadOnlyList<ImageResponse> Images { get; init; } = [];
}

/// <summary>The resulting like state for a post or comment.</summary>
public sealed record LikeResponse(bool Liked, int LikeCount);

/// <summary>Payload for adding a comment.</summary>
public sealed record CreateCommentRequest
{
    [Required, StringLength(3000, MinimumLength = 1)]
    public required string Body { get; init; }

    [Required, MaxArrayLength(ImageUploadLimits.MaxImages)]
    public string[] ImageKeys { get; init; } = [];
}

/// <summary>Application-wide configuration persisted as key/value database rows.</summary>
public sealed class GlobalConfig
{
    [StringLength(500)]
    public string CarImagesApiKey { get; set; } = "";

    [StringLength(500)]
    public string AutoDevApiKey { get; set; } = "";

    [Required, StringLength(50)]
    public string Theme { get; set; } = SiteThemes.Default;
}

/// <summary>An account shown in the administration panel.</summary>
public sealed record AdminUserResponse(
    Guid Id, string Email, string DisplayName, bool IsAdmin, bool IsDisabled);

/// <summary>Payload used by administrators to change an account role.</summary>
public sealed record UpdateUserRoleRequest
{
    public required bool IsAdmin { get; init; }
}

/// <summary>Payload used by administrators to enable or disable an account.</summary>
public sealed record UpdateUserDisabledRequest
{
    public required bool IsDisabled { get; init; }
}

/// <summary>A public user profile with forum activity and garage.</summary>
public sealed record UserProfileResponse(
    Guid Id,
    string DisplayName,
    string Bio,
    string AvatarUrl,
    DateTimeOffset CreatedAt,
    IReadOnlyList<PostResponse> Posts,
    IReadOnlyList<ProfileCommentResponse> Comments,
    IReadOnlyList<GarageCarResponse> Garage)
{
    public bool HasCustomAvatar { get; init; }
}

/// <summary>A comment shown on a user's profile with its discussion link.</summary>
public sealed record ProfileCommentResponse(
    Guid Id,
    Guid PostId,
    string PostTitle,
    string Body,
    DateTimeOffset CreatedAt);

/// <summary>A car saved in a user's garage.</summary>
public sealed record GarageCarResponse(
    Guid Id, string Make, string Model, int Year, string PhotoUrl, bool HasCustomPhoto,
    DateTimeOffset CreatedAt);

/// <summary>A vehicle with its owner, discussion, and combined discussion/comment like counts.</summary>
public sealed record TopGarageCarResponse(
    string Make, string Model, int Year, string PhotoUrl, int OwnerCount,
    int DiscussionCount, int LikeCount);

/// <summary>A car to add to the current user's garage.</summary>
public sealed record AddGarageCarRequest
{
    [Required, StringLength(100)]
    public required string Make { get; init; }

    [Required, StringLength(100)]
    public required string Model { get; init; }

    [CurrentYearRange]
    public required int Year { get; init; }
}
