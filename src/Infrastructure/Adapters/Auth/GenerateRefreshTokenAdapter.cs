using System.Buffers.Text;
using System.Security.Cryptography;
using Application.OutBoundPort.AuthRepository.Tokens;

namespace Infrastructure.Adapters.Auth
{
    // A new refresh token: a long random value nobody can guess. (It is not a JWT, just random text.)
    public sealed class GenerateRefreshTokenAdapter : IGenerateRefreshToken
    {
        public string GenerateRefreshToken()
        {
            // 32 random bytes from the operating system's secure random generator (not the predictable Random class).
            byte[] randomBytes = RandomNumberGenerator.GetBytes(32);

            // As text that is safe to send in JSON and URLs (Base64 with "-" and "_" instead of "+" and "/").
            return Base64Url.EncodeToString(randomBytes);
        }
    }
}
