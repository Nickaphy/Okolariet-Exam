using Application.Commands.AssetCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.AssetUseCases
{
    public interface IDeleteAssetUseCase
    {
        Task<Result> DeleteAsync(DeleteAssetCommand command, CancellationToken ct);
    }
}
