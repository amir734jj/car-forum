using System.Net;
using Refit;
using Shared;
using Microsoft.AspNetCore.Components;
using System.Text.Json;

namespace UI.Services;

internal sealed class ForumApiClient(
    IForumApi api,
    AccessTokenStore tokens,
    IConfiguration configuration,
    NavigationManager navigation)
{
    public async Task<UserResponse?> GetCurrentUserAsync(
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(await tokens.GetAsync()))
        {
            return null;
        }

        using var response = await api.GetCurrentUserAsync(cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            await tokens.ClearAsync();
            return null;
        }

        return response.Content;
    }

    public Task<UserResponse> UpdateAccountProfileAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default) =>
        api.UpdateAccountProfileAsync(request, cancellationToken);

    public async Task<AuthResponse> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await api.ChangePasswordAsync(request, cancellationToken);
        await tokens.SetAsync(response.AccessToken);
        return response;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        try
        {
            var response = await api.RegisterAsync(request);
            await tokens.SetAsync(response.AccessToken);
            return response;
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict &&
                                      !string.IsNullOrWhiteSpace(ex.Content))
        {
            var error = JsonSerializer.Deserialize(
                ex.Content,
                Serialization.ClientJsonContext.Default.RegistrationErrorResponse);
            throw new InvalidOperationException(
                error?.Error ?? "Unable to create this account.");
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            throw new InvalidOperationException(
                "Check your email and password, then try again.");
        }
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var response = await api.LoginAsync(request);
        await tokens.SetAsync(response.AccessToken);
        return response;
    }

    public async Task LogoutAsync()
    {
        await tokens.ClearAsync();
    }

    public Task<VehicleMakeResponse[]> GetMakesAsync(
        CancellationToken cancellationToken = default) =>
        api.GetMakesAsync(cancellationToken: cancellationToken);

    public Task<CarSearchResponse[]> SearchCarsAsync(
        string make, int year, string? model = null,
        CancellationToken cancellationToken = default) =>
        api.SearchCarsAsync(make, year, model, cancellationToken);

    public Task<CarSearchResponse[]> QuickSearchCarsAsync(
        string query, CancellationToken cancellationToken = default) =>
        api.QuickSearchCarsAsync(query, cancellationToken);

    public Task<PostResponse[]> GetPostsAsync(
        string? make = null, string? model = null, int? year = null) =>
        api.GetPostsAsync(make, model, year);

    public Task<TopGarageCarResponse[]> GetTopGarageCarsAsync() =>
        api.GetTopGarageCarsAsync();

    public async Task<PostDetailsResponse?> GetPostAsync(Guid id)
    {
        using var response = await api.GetPostAsync(id);
        return response.StatusCode == HttpStatusCode.NotFound
            ? null
            : response.Content;
    }

    public Task<PostResponse> CreatePostAsync(CreatePostRequest request) =>
        api.CreatePostAsync(request);

    public Task<CommentResponse> AddCommentAsync(
        Guid postId, CreateCommentRequest request) =>
        api.AddCommentAsync(postId, request);

    public Task<LikeResponse> TogglePostLikeAsync(Guid postId) =>
        api.TogglePostLikeAsync(postId);

    public Task<LikeResponse> ToggleCommentLikeAsync(Guid postId, Guid commentId) =>
        api.ToggleCommentLikeAsync(postId, commentId);

    public Task<GlobalConfig> GetGlobalConfigAsync() =>
        api.GetGlobalConfigAsync();

    public async Task SaveGlobalConfigAsync(GlobalConfig request)
    {
        using var response = await api.SaveGlobalConfigAsync(request);
        await response.EnsureSuccessfulAsync();
    }

    public async Task DeletePostAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await api.DeletePostAsync(id, cancellationToken);
        await response.EnsureSuccessfulAsync();
    }

    public async Task DeleteCommentAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await api.DeleteCommentAsync(id, cancellationToken);
        await response.EnsureSuccessfulAsync();
    }

    public Task<AdminUserResponse[]> GetAdminUsersAsync() =>
        api.GetAdminUsersAsync();

    public async Task UpdateUserRoleAsync(Guid userId, bool isAdmin)
    {
        using var response = await api.UpdateUserRoleAsync(
            userId, new UpdateUserRoleRequest { IsAdmin = isAdmin });
        await response.EnsureSuccessfulAsync();
    }

    public async Task UpdateUserDisabledAsync(Guid userId, bool isDisabled)
    {
        using var response = await api.UpdateUserDisabledAsync(
            userId, new UpdateUserDisabledRequest { IsDisabled = isDisabled });
        await response.EnsureSuccessfulAsync();
    }

    public async Task<ViewAsResponse> ViewAsUserAsync(Guid userId)
    {
        using var response = await api.ViewAsUserAsync(userId);
        await response.EnsureSuccessfulAsync();
        var viewAs = response.Content!;
        await tokens.SetAsync(viewAs.AccessToken);
        return viewAs;
    }

    public async Task<AuthResponse> RestoreViewAsAsync()
    {
        using var response = await api.RestoreViewAsAsync();
        await response.EnsureSuccessfulAsync();
        var auth = response.Content!;
        await tokens.SetAsync(auth.AccessToken);
        return auth;
    }

    public async Task<UserProfileResponse?> GetUserProfileAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await api.GetUserProfileAsync(id, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await response.EnsureSuccessfulAsync();
        return response.Content;
    }

    public Task<GarageCarResponse> AddGarageCarAsync(AddGarageCarRequest request) =>
        api.AddGarageCarAsync(request);

    public async Task<UserProfileResponse> UpdateProfileAsync(
        UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await api.UpdateProfileAsync(request, cancellationToken);
        await response.EnsureSuccessfulAsync();
        return response.Content!;
    }

    public async Task DeleteGarageCarAsync(Guid carId)
    {
        using var response = await api.DeleteGarageCarAsync(carId);
        await response.EnsureSuccessfulAsync();
    }

    public async Task UploadGaragePhotoAsync(
        Guid carId, Stream stream, string fileName, string contentType,
        CancellationToken cancellationToken = default)
    {
        var file = new StreamPart(stream, fileName, contentType);
        using var response = await api.UploadGaragePhotoAsync(
            carId, file, cancellationToken);
        await response.EnsureSuccessfulAsync();
    }

    public async Task DeleteGaragePhotoAsync(Guid carId)
    {
        using var response = await api.DeleteGaragePhotoAsync(carId);
        await response.EnsureSuccessfulAsync();
    }

    public async Task UploadAvatarAsync(
        Stream stream, string fileName, string contentType,
        CancellationToken cancellationToken = default)
    {
        var file = new StreamPart(stream, fileName, contentType);
        using var response = await api.UploadAvatarAsync(file, cancellationToken);
        await response.EnsureSuccessfulAsync();
    }

    public async Task DeleteAvatarAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await api.DeleteAvatarAsync(cancellationToken);
        await response.EnsureSuccessfulAsync();
    }

    public string ResolveApiUrl(string url) =>
        new Uri(new Uri(configuration["ApiBaseUrl"] ?? navigation.BaseUri), url).AbsoluteUri;
}

internal sealed class ForumAppState(ForumApiClient api, AccessTokenStore tokens)
{
    private Task? _initialization;

    public UserResponse? CurrentUser { get; private set; }
    public bool Loaded { get; private set; }

    public event Action? Changed;

    private bool _tokenClearSubscribed;

    public Task InitializeAsync()
    {
        if (Loaded)
        {
            return Task.CompletedTask;
        }

        if (!_tokenClearSubscribed)
        {
            tokens.TokenCleared += OnTokenCleared;
            _tokenClearSubscribed = true;
        }

        return _initialization ??= InitializeCoreAsync();
    }

    private async Task InitializeCoreAsync()
    {
        try
        {
            CurrentUser = await api.GetCurrentUserAsync();
        }
        finally
        {
            Loaded = true;
            _initialization = null;
            Changed?.Invoke();
        }
    }

    public async Task LoginAsync(LoginRequest request) =>
        SetUser((await api.LoginAsync(request)).User);

    public async Task RegisterAsync(RegisterRequest request) =>
        SetUser((await api.RegisterAsync(request)).User);

    public async Task ViewAsAsync(Guid userId) =>
        SetUser((await api.ViewAsUserAsync(userId)).User);

    public async Task RestoreViewAsAsync() =>
        SetUser((await api.RestoreViewAsAsync()).User);

    public void UpdateCurrentUser(UserResponse user) => SetUser(user);

    private void OnTokenCleared()
    {
        if (CurrentUser is not null)
        {
            SetUser(null);
        }
    }

    public async Task LogoutAsync()
    {
        await api.LogoutAsync();
        SetUser(null);
    }

    private void SetUser(UserResponse? user)
    {
        CurrentUser = user;
        Loaded = true;
        _initialization = null;
        Changed?.Invoke();
    }
}
