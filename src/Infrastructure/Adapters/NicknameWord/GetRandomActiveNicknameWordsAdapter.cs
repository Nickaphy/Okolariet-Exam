using Application.OutBoundPort.INicknameWordRepository;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Domain.Entities;

namespace Infrastructure.Adapters.Nickname
{
    public sealed class GetRandomActiveNicknameWordsAdapter(OkolarietDbContext db) : IGetRandomActiveAsync
    {
        // OrderBy(Guid.NewGuid()) becomes ORDER BY NEWID() on SQL Server: a random order computed in the
        // database, so only "count" rows are sent back. Fine for a list of about 100 words.
        public async Task<IReadOnlyList<NicknameWord>> GetRandomActiveAsync(int count, CancellationToken ct) =>
            await db.NicknameWords
                .AsNoTracking()
                .Where(w => w.IsActive)
                .OrderBy(_ => Guid.NewGuid())
                .Take(count)
                .ToListAsync(ct);
    }
}
