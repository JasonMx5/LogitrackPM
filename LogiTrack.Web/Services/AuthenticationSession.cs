namespace LogiTrack.Web.Services;

public sealed class AuthenticationSession
{
    private string? _accessToken;
    private DateTimeOffset _expiresAt;

    public bool IsAuthenticated
    {
        get
        {
            if (_accessToken is not null && _expiresAt <= DateTimeOffset.UtcNow)
            {
                Clear();
            }

            return _accessToken is not null;
        }
    }

    public DateTimeOffset? ExpiresAt => IsAuthenticated ? _expiresAt : null;

    internal string? GetAccessToken() => IsAuthenticated ? _accessToken : null;

    internal void Start(string accessToken, DateTimeOffset expiresAt)
    {
        _accessToken = accessToken;
        _expiresAt = expiresAt;
    }

    public void Clear()
    {
        _accessToken = null;
        _expiresAt = default;
    }
}
