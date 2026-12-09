using System.Net;
using Refit;
using Shared;

namespace UI.Services;

public sealed class ForumApiClient(IForumApi api, AccessTokenStore tokens)
{
    public async Task<UserResponse?> GetCurrentUserAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await api.GetCurrentUserAsync(cancellationToken);
        return response.StatusCode == HttpStatusCode.Unauthorized
            ? null
            : response.Content;
    }

    public Task<UserResponse> UpdateProfileAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default) =>
        api.UpdateProfileAsync(request, cancellationToken);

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
        var response = await api.RegisterAsync(request);
        await tokens.SetAsync(response.AccessToken);
        return response;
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

    public Task<PostResponse[]> GetPostsAsync(
        string? make = null, string? model = null, int? year = null) =>
        api.GetPostsAsync(make, model, year);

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
}

public sealed class ForumAppState(ForumApiClient api, AccessTokenStore tokens)
{
    public UserResponse? CurrentUser { get; private set; }
    public bool Loaded { get; private set; }

    public event Action? Changed;

    private bool _tokenClearSubscribed;

    public async Task InitializeAsync()
    {
        if (Loaded)
        {
            return;
        }

        if (!_tokenClearSubscribed)
        {
            tokens.TokenCleared += OnTokenCleared;
            _tokenClearSubscribed = true;
        }

        CurrentUser = await api.GetCurrentUserAsync();
        Loaded = true;
        Changed?.Invoke();
    }

    public async Task LoginAsync(LoginRequest request) =>
        SetUser((await api.LoginAsync(request)).User);

    public async Task RegisterAsync(RegisterRequest request) =>
        SetUser((await api.RegisterAsync(request)).User);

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
        Changed?.Invoke();
    }
}
