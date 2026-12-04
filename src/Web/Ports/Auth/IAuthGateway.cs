using Web.Api.Contracts;

namespace Web.Ports.Auth
{
    // Log in, renew and log out. Only AuthService uses it. Errors come as GatewayException
    // (401 = wrong credentials or login gone, 429 = locked, with RetryAfter).
    public interface IAuthGateway
    {
        Task<Token> Login(string email, string password, CancellationToken ct = default);
        Task<Token> Refresh(string refreshToken, CancellationToken ct = default);
        Task Logout(CancellationToken ct = default);
    }
}
