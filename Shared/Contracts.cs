using System.ComponentModel.DataAnnotations;

namespace Shared;

/// <summary>Credentials used to register a new forum account.</summary>
public sealed record RegisterRequest
{
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required, StringLength(100, MinimumLength = 8)]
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

/// <summary>The signed-in user's profile.</summary>
public sealed record UserResponse(
    Guid Id, string Email, string DisplayName, string Bio, bool IsAdmin);

/// <summary>A signed-in user and bearer token returned by authentication endpoints.</summary>
public sealed record AuthResponse(UserResponse User, string AccessToken);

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

    [Required, MaxLength(ImageUploadLimits.MaxImages)]
    public Guid[] ImageIds { get; init; } = [];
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
    string Author,
    DateTimeOffset CreatedAt,
    int CommentCount)
{
    public IReadOnlyList<ImageResponse> Images { get; init; } = [];
}

/// <summary>An uploaded image with an application-proxied viewing URL.</summary>
public sealed record ImageResponse(Guid Id, string Url);

/// <summary>A post with its comments.</summary>
public sealed record PostDetailsResponse(PostResponse Post, IReadOnlyList<CommentResponse> Comments);

/// <summary>A comment belonging to a post.</summary>
public sealed record CommentResponse(
    Guid Id,
    string Body,
    string Author,
    DateTimeOffset CreatedAt)
{
    public IReadOnlyList<ImageResponse> Images { get; init; } = [];
}

/// <summary>Payload for adding a comment.</summary>
public sealed record CreateCommentRequest
{
    [Required, StringLength(3000, MinimumLength = 1)]
    public required string Body { get; init; }

    [Required, MaxLength(ImageUploadLimits.MaxImages)]
    public Guid[] ImageIds { get; init; } = [];
}

/// <summary>Application-wide configuration persisted as key/value database rows.</summary>
public sealed class GlobalConfig
{
    [StringLength(500)]
    public string AutoDevApiKey { get; set; } = "";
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
