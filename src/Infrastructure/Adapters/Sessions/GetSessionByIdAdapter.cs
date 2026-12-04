using Domain.Entities;
using Infrastructure.Database;
using Application.OutBoundPort.ISessionRepository;

namespace Infrastructure.Adapters.Sessions
{
    public sealed class GetSessionByIdAdapter(OkolarietDbContext db) : IGetSessionByIdAsync
    {
        public async Task<Session?> GetSessionByIdAsync(Guid sessionId, CancellationToken ct)
        {
            return await db.Sessions.FindAsync([sessionId], ct);
        }
    }
}
