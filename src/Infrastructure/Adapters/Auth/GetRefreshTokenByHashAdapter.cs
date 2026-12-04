using Application.OutBoundPort.AuthRepository.RefreshToken;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using RefreshTokenEntity = Domain.Entities.AuthEntities.RefreshToken;

namespace Infrastructure.Adapters.Auth
{
    public sealed class GetRefreshTokenByHashAdapter(OkolarietDbContext db) : IGetRefreshTokenByHashAsync
    {
        // Only the hash is stored, so lookup is by hash. Tracked on purpose: RefreshTokensUseCase sets UsedAt.
        public Task<RefreshTokenEntity?> GetRefreshTokenByHashAsync(string tokenHash, CancellationToken ct = default) =>
            db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);
    }
}
