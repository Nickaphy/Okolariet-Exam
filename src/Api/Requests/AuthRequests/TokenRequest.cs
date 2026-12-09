using System.ComponentModel.DataAnnotations;

namespace Api.Requests.AuthRequests
{
    // POST /auth/tokens. One request, two grant types: "password" (Email + Password) or "refresh_token"
    // (swap a RefreshToken for new tokens). Which other fields are needed depends on GrantType, so AuthController checks them.
    public sealed record TokenRequest(
        [Required] string GrantType,
        string? Email,
        [MaxLength(128)] string? Password,
        string? RefreshToken)
    {
        public const string PasswordGrant = "password";
        public const string RefreshTokenGrant = "refresh_token";
    }
}
