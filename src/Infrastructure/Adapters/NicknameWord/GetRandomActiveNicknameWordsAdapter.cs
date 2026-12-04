using Application.OutBoundPort.INicknameWordRepository;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Domain.Entities;

namespace Infrastructure.Adapters.Nickname
{
    public sealed class GetRandomActiveNicknameWordsAdapter(OkolarietDbContext db) : IGetRandomActiveAsync
    {
        // ORDER BY NEWID() in SQL Server: random order in the database, only "count" rows come back. Fine for about 100 words.
        public async Task<IReadOnlyList<NicknameWord>> GetRandomActiveAsync(int count, CancellationToken ct) =>
            await db.NicknameWords
                .AsNoTracking()
                .Where(w => w.IsActive)
                .OrderBy(_ => Guid.NewGuid())
                .Take(count)
                .ToListAsync(ct);
    }
}
