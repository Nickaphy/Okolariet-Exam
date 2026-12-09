using Domain.Entities;

namespace Application.OutBoundPort.AssetRepository
{
    public interface IAddAssetAsync
    {
        Task AddAssetAsync(Asset asset, CancellationToken ct);
    }
}