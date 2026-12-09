using Domain.Entities;

namespace Application.OutBoundPort.AssetRepository
{
    public interface IAssetInUseAsync
    {
        Task<bool> AssetInUseAsync(Guid assetId, CancellationToken ct);
    }
}