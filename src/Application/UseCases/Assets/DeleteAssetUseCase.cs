using Application.OutBoundPort.IAssetRepository;
using Application.InBoundPort.IAssetUseCases;
using Application.Commands.AssetCommands;
using Application.OutBoundPort.IFileStorage;
using Application.ErrorMessages;
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Assets
{
    public class DeleteAssetUseCase(
    IGetAssetByIdAsync getAsset,
    IAssetInUseAsync assetInUse,
    IDeleteAssetAsync deleteAsset,
    IDeleteFileAsync deleteFile,
    ILogger<DeleteAssetUseCase>? logger = null) : IDeleteAssetUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<DeleteAssetUseCase>.Instance;

        public async Task<Result> DeleteAsync(DeleteAssetCommand cmd, CancellationToken ct)
        {
            try
            {
                var asset = await getAsset.GetAssetByIdAsync(cmd.AssetId, ct);
                if (asset is null)
                    return Result.Fail(new NotFoundError("Asset not found."));

                if (await assetInUse.AssetInUseAsync(asset.Id, ct))
                    return Result.Fail(new ConflictError("The asset is still used by a question, answer or template."));

                await deleteAsset.DeleteAssetAsync(asset, ct);          // Delete the row first, then the file.
                await deleteFile.DeleteFileAsync(asset.StoredName, ct);
                return Result.Ok();
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteAssetUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}