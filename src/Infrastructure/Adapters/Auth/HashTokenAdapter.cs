using System.Security.Cryptography;
using System.Text;
using Application.OutBoundPort.AuthRepository.Tokens;

namespace Infrastructure.Adapters.Auth
{
    // Refresh tokens are stored only as a hash (like passwords).
    public sealed class HashTokenAdapter : IHashToken
    {
        public string HashToken(string token)
        {
            byte[] tokenBytes = Encoding.UTF8.GetBytes(token);

            byte[] hashBytes = SHA256.HashData(tokenBytes);

            return Convert.ToHexString(hashBytes);
        }
    }
}
