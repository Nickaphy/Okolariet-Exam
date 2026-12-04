using Api.Helpers;
using Api.Requests.AuthRequests;
using Api.Responses.AuthResponses;
using Application.Auth;
using Application.Commands.AuthCommands;
using Application.InBoundPort.AuthUseCases;
using FluentResults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Api.Controllers
{
    // Log in, renew a login, log out.
    // TODO: password reset.
    [ApiController]
    [Route("api/v1/auth/tokens")]
    public sealed class AuthController : ControllerBase
    {
        // The grant type decides what happens (see TokenRequest). Anonymous and rate limited.
        [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
        public async Task<IActionResult> CreateToken([FromBody] TokenRequest request,
            [FromServices] ILoginUseCase login,
            [FromServices] IRefreshTokensUseCase refresh,
            CancellationToken ct)
        {
            Result<AuthTokens> result;
            switch (request.GrantType)
            {
                case TokenRequest.PasswordGrant:
                    if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
                        return Invalid("email and password are required for the password grant.");
                    result = await login.ExecuteAsync(new LoginCommand(request.Email, request.Password), ct);
                    break;

                case TokenRequest.RefreshTokenGrant:
                    if (string.IsNullOrWhiteSpace(request.RefreshToken))
                        return Invalid("refreshToken is required for the refresh_token grant.");
                    result = await refresh.ExecuteAsync(new RefreshTokenCommand(request.RefreshToken), ct);
                    break;

                default:
                    return Invalid("grantType must be 'password' or 'refresh_token'.");
            }

            if (result.IsFailed) return this.ToProblem(result);

            // 201 as in the contract; tokens must never be cached.
            var t = result.Value;
            Response.Headers.CacheControl = "no-store";
            return StatusCode(StatusCodes.Status201Created,
                new TokenResponse(t.AccessToken, "Bearer", t.AccessTokenExpiresAt, t.RefreshToken, t.RefreshTokenExpiresAt));
        }

        // Revokes the login, so its refresh token stops working. The access token is stateless and works until it expires
        // (15 minutes at most), so the editor discards it too.
        [HttpDelete("current"), Authorize]
        public async Task<IActionResult> Logout([FromServices] ILogoutUseCase useCase, CancellationToken ct)
        {
            await useCase.ExecuteAsync(new LogoutCommand(User.GetLoginId()), ct);
            return NoContent();
        }

        private IActionResult Invalid(string detail) =>
            Problem(detail: detail, statusCode: StatusCodes.Status400BadRequest, title: "Bad Request");
    }
}
