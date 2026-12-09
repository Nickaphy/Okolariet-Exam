using Application.OutBoundPort.AuthRepository.Logins;
using Domain.Entities.AuthEntities;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Auth
{
    public sealed class UpdateLoginAdapter(OkolarietDbContext db) : IUpdateLoginAsync
    {
        public async Task UpdateLoginAsync(StaffLogin login, CancellationToken ct = default)
        {
            // No db.Update(): the entity is tracked (GetLoginByIdAdapter), so change detection saves exactly what changed.
            await db.SaveChangesAsync(ct);
        }
    }
}
