using Application.OutBoundPort.IAssetRepository;
using Domain.Entities;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Assets
{
    public sealed class DeleteAssetAdapter(OkolarietDbContext db) : IDeleteAssetAsync
    {
        // Deletes the file's row. Deleted (hidden) questions and answers may still point at the file; those links
        // are cleared first, because their foreign key is NoAction and the database would otherwise refuse.
        // They are hidden anyway, and their statistics are kept. All in one transaction.
        public async Task DeleteAssetAsync(Asset asset, CancellationToken ct)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);

            await db.Questions
                .Where(q => q.AssetId == asset.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(q => q.AssetId, (Guid?)null), ct);

            await db.Answers
                .Where(a => a.AssetId == asset.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.AssetId, (Guid?)null), ct);

            db.Assets.Remove(asset);
            await db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);
        }
    }
}
