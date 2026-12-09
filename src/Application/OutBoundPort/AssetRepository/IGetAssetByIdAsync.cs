using Domain.Entities;

namespace Application.OutBoundPort.AssetRepository
{
    public interface IGetAssetByIdAsync
    {
        Task<Asset?> GetAssetByIdAsync(Guid assetId, CancellationToken ct);
    }
}