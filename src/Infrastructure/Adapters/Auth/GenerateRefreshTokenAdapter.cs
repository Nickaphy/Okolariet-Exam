using System.Buffers.Text;
using System.Security.Cryptography;
using Application.OutBoundPort.AuthRepository.Tokens;

namespace Infrastructure.Adapters.Auth
{
    // A long random value nobody can guess (not a JWT).
    public sealed class GenerateRefreshTokenAdapter : IGenerateRefreshToken
    {
        public string GenerateRefreshToken()
        {
            byte[] randomBytes = RandomNumberGenerator.GetBytes(32);

            return Base64Url.EncodeToString(randomBytes);
        }
    }
}
