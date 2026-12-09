using Application.OutBoundPort.AuthRepository.RefreshToken;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using RefreshTokenEntity = Domain.Entities.AuthEntities.RefreshToken;

namespace Infrastructure.Adapters.Auth
{
    public sealed class UpdateRefreshTokenAdapter(OkolarietDbContext db) : IUpdateRefreshTokenAsync
    {
        public async Task UpdateRefreshTokenAsync(RefreshTokenEntity token, CancellationToken ct = default)
        {
            // No db.Update(): the entity is tracked (GetRefreshTokenByHashAdapter), so change detection saves exactly what changed.
            await db.SaveChangesAsync(ct);
        }
    }
}
