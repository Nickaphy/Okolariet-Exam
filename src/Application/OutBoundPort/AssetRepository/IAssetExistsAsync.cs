using Domain.Entities;

namespace Application.OutBoundPort.AssetRepository
{
    public interface IAssetExistsAsync
    {
        Task<bool> AssetExistsAsync(Guid assetId, CancellationToken ct);
    }
}