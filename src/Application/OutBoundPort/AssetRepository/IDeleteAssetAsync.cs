using Domain.Entities;

namespace Application.OutBoundPort.AssetRepository
{
    public interface IDeleteAssetAsync
    {
        Task DeleteAssetAsync(Asset asset, CancellationToken ct);
    }
}