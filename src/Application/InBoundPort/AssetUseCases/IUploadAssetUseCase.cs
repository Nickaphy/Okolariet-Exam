using Application.Commands.AssetCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.AssetUseCases
{
    public interface IUploadAssetUseCase
    {
        Task<Result<Asset>> UploadAsync(UploadAssetCommand command, CancellationToken ct);
    }
}