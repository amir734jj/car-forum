using System.ComponentModel.DataAnnotations;

namespace Shared;

/// <summary>Credentials used to register a new forum account.</summary>
public sealed record RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MinLength(8), MaxLength(100)]
    public required string Password { get; init; }

    [Required, MinLength(2), MaxLength(100)]
    public required string DisplayName { get; init; }
}

/// <summary>Credentials used to sign in.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MaxLength(100)]
    public required string Password { get; init; }
}

/// <summary>The signed-in user's public profile.</summary>
public sealed record UserResponse(Guid Id, string Email, string DisplayName, bool IsAdmin);

/// <summary>A signed-in user and bearer token returned by authentication endpoints.</summary>
public sealed record AuthResponse(UserResponse User, string AccessToken);

/// <summary>A make and model returned by the vehicle catalog.</summary>
public sealed record CarSearchResponse(int MakeId, string Make, int ModelId, string Model, int Year);

/// <summary>A vehicle make returned by the vehicle catalog.</summary>
public sealed record VehicleMakeResponse(int Id, string Name);

/// <summary>Payload for creating a forum post about a car.</summary>
public sealed record CreatePostRequest
{
    [Required, MaxLength(100)]
    public required string Make { get; init; }

    [Required, MaxLength(100)]
    public required string Model { get; init; }

    [Range(1900, 2100)]
    public required int Year { get; init; }

    [Required, MinLength(3), MaxLength(160)]
    public required string Title { get; init; }

    [Required, MinLength(3), MaxLength(10000)]
    public required string Body { get; init; }

    [StringLength(17, MinimumLength = 17)]
    public string? Vin { get; init; }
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
    int CommentCount);

/// <summary>A post with its comments.</summary>
public sealed record PostDetailsResponse(PostResponse Post, IReadOnlyList<CommentResponse> Comments);

/// <summary>A comment belonging to a post.</summary>
public sealed record CommentResponse(
    Guid Id,
    string Body,
    string Author,
    DateTimeOffset CreatedAt);

/// <summary>Payload for adding a comment.</summary>
public sealed record CreateCommentRequest
{
    [Required, MinLength(1), MaxLength(3000)]
    public required string Body { get; init; }
}

/// <summary>Application-wide configuration persisted as key/value database rows.</summary>
public sealed class GlobalConfig
{
    [MaxLength(500)]
    public string AutoDevApiKey { get; set; } = "";
}

/// <summary>An account shown in the administration panel.</summary>
public sealed record AdminUserResponse(Guid Id, string Email, string DisplayName, bool IsAdmin);

/// <summary>Payload used by administrators to change an account role.</summary>
public sealed record UpdateUserRoleRequest
{
    public required bool IsAdmin { get; init; }
}
