using Refit;
using Shared;

namespace UI.Interfaces;

internal interface IForumApi
{
    [Get("/api/auth/me")]
    Task<ApiResponse<UserResponse>> GetCurrentUserAsync(
        CancellationToken cancellationToken = default);

    [Put("/api/auth/profile")]
    Task<UserResponse> UpdateAccountProfileAsync(
        [Body] UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    [Post("/api/auth/change-password")]
    Task<AuthResponse> ChangePasswordAsync(
        [Body] ChangePasswordRequest request,
        CancellationToken cancellationToken = default);

    [Post("/api/auth/register")]
    Task<AuthResponse> RegisterAsync(
        [Body] RegisterRequest request, CancellationToken cancellationToken = default);

    [Post("/api/auth/login")]
    Task<AuthResponse> LoginAsync(
        [Body] LoginRequest request, CancellationToken cancellationToken = default);

    [Post("/api/auth/logout")]
    Task<IApiResponse> LogoutAsync(CancellationToken cancellationToken = default);

    [Get("/api/makes")]
    Task<VehicleMakeResponse[]> GetMakesAsync(
        [AliasAs("search")] string? search = null,
        CancellationToken cancellationToken = default);

    [Get("/api/cars")]
    Task<CarSearchResponse[]> SearchCarsAsync(
        [AliasAs("make")] string make,
        [AliasAs("year")] int year,
        [AliasAs("model")] string? model = null,
        CancellationToken cancellationToken = default);

    [Get("/api/cars/quick-search")]
    Task<CarSearchResponse[]> QuickSearchCarsAsync(
        [AliasAs("query")] string query,
        CancellationToken cancellationToken = default);

    [Get("/api/posts")]
    Task<PostResponse[]> GetPostsAsync(
        [AliasAs("make")] string? make = null,
        [AliasAs("model")] string? model = null,
        [AliasAs("year")] int? year = null,
        CancellationToken cancellationToken = default);

    [Get("/api/top-cars")]
    Task<TopGarageCarResponse[]> GetTopGarageCarsAsync(
        CancellationToken cancellationToken = default);

    [Get("/api/posts/{id}")]
    Task<ApiResponse<PostDetailsResponse>> GetPostAsync(
        Guid id, CancellationToken cancellationToken = default);

    [Post("/api/posts")]
    Task<PostResponse> CreatePostAsync(
        [Body] CreatePostRequest request,
        CancellationToken cancellationToken = default);

    [Post("/api/posts/{postId}/comments")]
    Task<CommentResponse> AddCommentAsync(
        Guid postId,
        [Body] CreateCommentRequest request,
        CancellationToken cancellationToken = default);

    [Post("/api/posts/{postId}/likes")]
    Task<LikeResponse> TogglePostLikeAsync(
        Guid postId, CancellationToken cancellationToken = default);

    [Post("/api/posts/{postId}/comments/{commentId}/likes")]
    Task<LikeResponse> ToggleCommentLikeAsync(
        Guid postId, Guid commentId, CancellationToken cancellationToken = default);

    [Get("/api/admin/config")]
    Task<GlobalConfig> GetGlobalConfigAsync(
        CancellationToken cancellationToken = default);

    [Put("/api/admin/config")]
    Task<IApiResponse> SaveGlobalConfigAsync(
        [Body] GlobalConfig request,
        CancellationToken cancellationToken = default);

    [Delete("/api/admin/posts/{id}")]
    Task<IApiResponse> DeletePostAsync(
        Guid id, CancellationToken cancellationToken = default);

    [Delete("/api/admin/comments/{id}")]
    Task<IApiResponse> DeleteCommentAsync(
        Guid id, CancellationToken cancellationToken = default);

    [Get("/api/admin/users")]
    Task<AdminUserResponse[]> GetAdminUsersAsync(
        CancellationToken cancellationToken = default);

    [Put("/api/admin/users/{userId}/role")]
    Task<IApiResponse> UpdateUserRoleAsync(
        Guid userId,
        [Body] UpdateUserRoleRequest request,
        CancellationToken cancellationToken = default);

    [Put("/api/admin/users/{userId}/disabled")]
    Task<IApiResponse> UpdateUserDisabledAsync(
        Guid userId,
        [Body] UpdateUserDisabledRequest request,
        CancellationToken cancellationToken = default);

    [Post("/api/admin/users/{userId}/view-as")]
    Task<ApiResponse<ViewAsResponse>> ViewAsUserAsync(
        Guid userId, CancellationToken cancellationToken = default);

    [Post("/api/auth/view-as/restore")]
    Task<ApiResponse<AuthResponse>> RestoreViewAsAsync(
        CancellationToken cancellationToken = default);

    [Get("/api/users/{id}")]
    Task<ApiResponse<UserProfileResponse>> GetUserProfileAsync(
        Guid id, CancellationToken cancellationToken = default);

    [Put("/api/users/me/profile")]
    Task<ApiResponse<UserProfileResponse>> UpdateProfileAsync(
        [Body] UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    [Post("/api/users/me/garage")]
    Task<GarageCarResponse> AddGarageCarAsync(
        [Body] AddGarageCarRequest request,
        CancellationToken cancellationToken = default);

    [Delete("/api/users/me/garage/{carId}")]
    Task<IApiResponse> DeleteGarageCarAsync(
        Guid carId, CancellationToken cancellationToken = default);

    [Multipart]
    [Post("/api/users/me/garage/{carId}/photo")]
    Task<IApiResponse> UploadGaragePhotoAsync(
        Guid carId,
        [AliasAs("file")] StreamPart file,
        CancellationToken cancellationToken = default);

    [Delete("/api/users/me/garage/{carId}/photo")]
    Task<IApiResponse> DeleteGaragePhotoAsync(
        Guid carId, CancellationToken cancellationToken = default);

    [Multipart]
    [Post("/api/users/me/avatar")]
    Task<IApiResponse> UploadAvatarAsync(
        [AliasAs("file")] StreamPart file,
        CancellationToken cancellationToken = default);

    [Delete("/api/users/me/avatar")]
    Task<IApiResponse> DeleteAvatarAsync(
        CancellationToken cancellationToken = default);
}
