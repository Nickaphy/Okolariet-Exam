using Application.OutBoundPort.IAssetRepository;
using Application.InBoundPort.IAssetUseCases;
using Application.OutBoundPort.IFileStorage;  
using Domain.Entities;
using FluentResults;
using Application.ErrorMessages;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Assets
{
    public class GetAssetUseCase(IGetAssetByIdAsync getAsset, IOpenFileAsync openFile, ILogger<GetAssetUseCase>? logger = null) : IGetAssetUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<GetAssetUseCase>.Instance;

        public async Task<Result<(Asset asset, Stream Content)>> GetAsync(Guid id, CancellationToken ct)
        {
            try
            {
                var asset = await getAsset.GetAssetByIdAsync(id, ct);
                if (asset is null)
                    return Result.Fail(new NotFoundError("Asset not found."));

                var stream = await openFile.OpenFileAsync(asset.StoredName, ct);
                if (stream is null)
                    return Result.Fail(new NotFoundError("Asset file is missing."));

                return Result.Ok((asset, stream));
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetAssetUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}