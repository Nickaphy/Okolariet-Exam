using Application.OutBoundPort.IAssetRepository;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Assets
{
    public sealed class AssetInUseAdapter(OkolarietDbContext db) : IAssetInUseAsync
    {
        // Is the file used anywhere staff can see it (a page field, an active question, or an answer of an active question)?
        // Soft-deleted questions and answers don't count; DeleteAssetAdapter clears those hidden references when the file is deleted.
        public async Task<bool> AssetInUseAsync(Guid assetId, CancellationToken ct)
        {
            if (await db.ModdedTemplateItems.AnyAsync(i => i.AssetId == assetId, ct))
                return true;

            if (await db.Questions.AnyAsync(q => q.AssetId == assetId && q.IsActive, ct))
                return true;

            var activeQuestionIds = db.Questions.Where(q => q.IsActive).Select(q => q.Id);
            return await db.Answers.AnyAsync(
                a => a.AssetId == assetId && a.IsActive && activeQuestionIds.Contains(a.QuestionId), ct);
        }
    }
}
