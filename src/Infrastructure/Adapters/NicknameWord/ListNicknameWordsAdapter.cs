using Application.Helpers;
using Application.OutBoundPort.INicknameWordRepository;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Domain.Entities;

namespace Infrastructure.Adapters.Nickname
{
    public sealed class ListNicknameWordsAdapter(OkolarietDbContext db) : IListPagedAsync
    {
        public async Task<PagedList<NicknameWord>> ListPagedAsync(int page, int pageSize, CancellationToken ct)
        {
            var total = await db.NicknameWords.CountAsync(ct);
            var items = await db.NicknameWords
                .AsNoTracking()
                .OrderBy(w => w.Text)
                .ThenBy(w => w.Id)   // tie-breaker, so pages never overlap
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return new PagedList<NicknameWord>(items, page, pageSize, total);
        }
    }
}
