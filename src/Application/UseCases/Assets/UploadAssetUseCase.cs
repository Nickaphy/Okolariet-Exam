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
public class UploadAssetUseCase(
    ISaveFileAsync saveFile,
    IAddAssetAsync addAsset,
    TimeProvider time,
    ILogger<UploadAssetUseCase>? logger = null) : IUploadAssetUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<UploadAssetUseCase>.Instance;

        public async Task<Result<Asset>> UploadAsync(UploadAssetCommand cmd, CancellationToken ct)
        {
            try
            {
                var kind = Asset.KindFromContentType(cmd.ContentType);
                if (kind is null)
                    return Result.Fail(new BusinessRuleError("File type not allowed."));

                if (cmd.SizeBytes > Asset.MaxBytesFor(kind.Value))
                    return Result.Fail(new BusinessRuleError("File is too large."));

                // Same rules as Asset.Create, checked before the file is written so a failed upload leaves no orphaned file.
                if (string.IsNullOrWhiteSpace(cmd.OriginalName))
                    return Result.Fail(new BusinessRuleError("Name required."));

                if (cmd.SizeBytes <= 0)
                    return Result.Fail(new BusinessRuleError("File is empty."));

                var storedName = await saveFile.SaveFileAsync(cmd.Content, cmd.ContentType, ct);
                var asset = Asset.Create(kind.Value, cmd.OriginalName, storedName, cmd.ContentType, cmd.SizeBytes, time.GetUtcNow());
                await addAsset.AddAssetAsync(asset, ct);
                return Result.Ok(asset);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(UploadAssetUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}