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
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<UploadAssetUseCase>.Instance;

        public async Task<Result<Asset>> UploadAsync(UploadAssetCommand cmd, CancellationToken ct)
        {
            try
            {
                var kind = Asset.KindFromContentType(cmd.ContentType);
                if (kind is null)
                    return Result.Fail(new BusinessRuleError("File type not allowed."));
                    // should become 415

                if (cmd.SizeBytes > Asset.MaxBytesFor(kind.Value))
                    return Result.Fail(new BusinessRuleError("File is too large."));
                    // should become 413

                // Check the same rules as Asset.Create BEFORE the file is written to disk.
                // Otherwise a failed upload would leave an orphaned file behind.
                if (string.IsNullOrWhiteSpace(cmd.OriginalName))
                    return Result.Fail(new BusinessRuleError("Name required."));

                if (cmd.SizeBytes <= 0)
                    return Result.Fail(new BusinessRuleError("File is empty."));

                var storedName = await saveFile.SaveFileAsync(cmd.Content, cmd.ContentType, ct);
                var asset = Asset.Create(kind.Value, cmd.OriginalName, storedName, cmd.ContentType, cmd.SizeBytes, time.GetUtcNow());
                await addAsset.AddAssetAsync(asset, ct);
                return Result.Ok(asset);
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(UploadAssetUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}