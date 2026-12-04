using Application.OutBoundPort.IAssetRepository;
using Application.InBoundPort.IAssetUseCases;
using Domain.Entities;
using Domain.Enums;
using FluentResults;
using Application.Helpers;
using Application.ErrorMessages;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Assets
{
    public class ListAssetsUseCase(IListAssetsAsync listAssets, ILogger<ListAssetsUseCase>? logger = null) : IListAssetsUseCase
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<ListAssetsUseCase>.Instance;

        public async Task<Result<PagedList<Asset>>> ListAsync(AssetKind? kind, int page, int pageSize, CancellationToken ct)
        {
            try
            {
                return Result.Ok(await listAssets.ListAssetsAsync(kind, page, pageSize, ct));
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListAssetsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}