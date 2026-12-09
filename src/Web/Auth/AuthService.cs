using System.Net;
using Web.Api.Contracts;
using Web.Exceptions;
using Web.Ports.Auth;

namespace Web.Auth;

public enum LoginOutcome { Success, InvalidCredentials, TooManyAttempts, Offline, Failed }

public sealed record LoginResult(LoginOutcome Outcome, TimeSpan? RetryAfter = null);

// Login, token refresh and logout for staff, through IAuthGateway.
// The access token (JWT) is sent with every call and lasts 15 minutes. The refresh token lasts until the login ends
// (8 hours) and can be used ONCE: presenting an old one again makes the server end the whole login.
// So only one refresh may run at a time, and tokens are always read fresh from TokenStore (another window may have refreshed).
public sealed class AuthService(IAuthGateway gateway, TokenStore store)
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    // Refresh a little early so a call never arrives with a token that just expired.
    private static readonly TimeSpan ExpirySkew = TimeSpan.FromSeconds(30);

    // Raised on login, logout or a lost login; JwtAuthStateProvider listens.
    public event Action? AuthenticationChanged;

    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        try
        {
            await SaveAsync(await gateway.Login(email, password, ct));
            AuthenticationChanged?.Invoke();
            return new LoginResult(LoginOutcome.Success);
        }
        catch (GatewayException e)
        {
            return e.StatusCode switch
            {
                // Same answer whether the e-mail exists or not, like the API.
                HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest => new LoginResult(LoginOutcome.InvalidCredentials),
                // 5 wrong passwords: locked for 15 minutes (Retry-After says how long).
                HttpStatusCode.TooManyRequests => new LoginResult(LoginOutcome.TooManyAttempts, e.RetryAfter),
                _ => new LoginResult(LoginOutcome.Failed)
            };
        }
        catch (HttpRequestException)
        {
            return new LoginResult(LoginOutcome.Offline);
        }
    }

    // A token valid for a few more seconds, refreshing first if needed. null = not logged in.
    public async Task<string?> GetAccessTokenAsync(CancellationToken ct = default)
    {
        var current = await store.GetAsync();
        if (current is null) return null;
        if (current.ExpiresAt - ExpirySkew > DateTimeOffset.UtcNow) return current.AccessToken;

        return await RefreshAsync(current.AccessToken, ct);
    }

    // Called when the server rejected the token (or it is about to expire).
    // Returns a new access token, or null if the login is gone.
    public async Task<string?> RefreshAsync(string rejectedAccessToken, CancellationToken ct = default)
    {
        await _refreshLock.WaitAsync(ct);
        try
        {
            var current = await store.GetAsync();
            if (current is null) return null;

            // Someone else (another call or window) refreshed meanwhile: use their token.
            if (current.AccessToken != rejectedAccessToken && current.ExpiresAt - ExpirySkew > DateTimeOffset.UtcNow)
                return current.AccessToken;

            // The 8-hour login is over: no point asking the server.
            if (current.RefreshExpiresAt <= DateTimeOffset.UtcNow)
            {
                await SignOutLocallyAsync();
                return null;
            }

            var token = await gateway.Refresh(current.RefreshToken, ct);
            await SaveAsync(token);
            return token.AccessToken;
        }
        catch (GatewayException e) when (e.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
        {
            // The server ended the login (logout, password change, token reuse): forget it here too.
            await SignOutLocallyAsync();
            return null;
        }
        catch (Exception e) when (e is GatewayException or HttpRequestException)
        {
            // 429, 5xx or offline: keep the login and let this call fail; the next one tries again.
            return null;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    // Never throws: offline, the login is simply forgotten here.
    public async Task LogoutAsync()
    {
        try
        {
            if (await GetAccessTokenAsync() is not null)
                await gateway.Logout();
        }
        catch (Exception e) when (e is GatewayException or HttpRequestException)
        {
            // Already logged out on the server, or offline: forget the login locally anyway.
        }

        await SignOutLocallyAsync();
    }

    private async Task SignOutLocallyAsync()
    {
        await store.ClearAsync();
        AuthenticationChanged?.Invoke();
    }

    private ValueTask SaveAsync(Token token) => store.SetAsync(new StoredToken(
        token.AccessToken, token.ExpiresAt, token.RefreshToken, token.RefreshExpiresAt));
}
