using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.AssetUseCases
{
    public interface IGetAssetUseCase
    {
        Task<Result<(Asset asset, Stream Content)>> GetAsync(Guid id, CancellationToken ct);
    }
}
