using Blazored.SessionStorage;

namespace UI.Services;

internal sealed class AccessTokenStore(ISessionStorageService storage)
{
    private const string Key = "car-forum-access-token";
    private string? _token;

    public event Action? TokenCleared;

    public async Task<string?> GetAsync()
    {
        if (_token is not null)
            return _token;

        _token = await storage.GetItemAsync<string?>(Key);
        return _token;
    }

    public async Task SetAsync(string token)
    {
        _token = token;
        await storage.SetItemAsync(Key, token);
    }

    public async Task ClearAsync()
    {
        _token = null;
        await storage.RemoveItemAsync(Key);
        TokenCleared?.Invoke();
    }
}
