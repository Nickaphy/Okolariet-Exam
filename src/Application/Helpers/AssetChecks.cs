using Application.OutBoundPort.IAssetRepository;
using Domain.ValueObjects;

namespace Application.Helpers
{
    public static class AssetChecks
    {
        // True when every picture/file used by the answers exists (null list or no assets = true).
        public static async Task<bool> AllExistAsync(this IAssetExistsAsync assets, IReadOnlyList<AnswerData>? answers, CancellationToken ct)
        {
            foreach (var id in (answers ?? []).Select(a => a.AssetId).OfType<Guid>().Distinct())
                if (!await assets.AssetExistsAsync(id, ct))
                    return false;
            return true;
        }
    }
}
