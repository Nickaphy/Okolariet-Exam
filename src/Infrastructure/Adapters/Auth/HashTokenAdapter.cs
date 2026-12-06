using System.Security.Cryptography;
using System.Text;
using Application.OutBoundPort.AuthRepository.Tokens;

namespace Infrastructure.Adapters.Auth
{
    // Refresh tokens are never stored as they are, only as a hash (like passwords).
    public sealed class HashTokenAdapter : IHashToken
    {
        public string HashToken(string token)
        {
            // 1. The token text as bytes (the hash function works on bytes, not text).
            byte[] tokenBytes = Encoding.UTF8.GetBytes(token);

            // 2. SHA-256: always 32 bytes out, and the same token always gives the same hash.
            byte[] hashBytes = SHA256.HashData(tokenBytes);

            // 3. Back to text so it fits in a string column: each byte as two hex digits (0-9, A-F), -> 3F2A
            return Convert.ToHexString(hashBytes);
        }
    }
}
