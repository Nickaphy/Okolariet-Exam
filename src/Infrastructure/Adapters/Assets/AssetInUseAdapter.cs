using Application.OutBoundPort.IAssetRepository;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Assets
{
    public sealed class AssetInUseAdapter(OkolarietDbContext db) : IAssetInUseAsync
    {
        // Is the file used anywhere staff can see it? A page field, an active question, or an active answer
        // of an active question.
        //
        // Deleted (soft-deleted) questions and answers don't count: staff can't see them, so they could never
        // remove the file from them, and the file could never be deleted. DeleteAssetAdapter clears those
        // hidden references when the file is deleted.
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
