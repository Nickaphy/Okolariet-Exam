using Application.ErrorMessages;
using Application.InBoundPort.IVersionUseCases;
using Application.OutBoundPort.IVersionRepository;
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Versions
{
    // The latest published version of a project; called by the kiosk.
    public class GetLatestVersionUseCase(IGetLatestVersionAsync getLatest, ILogger<GetLatestVersionUseCase>? logger = null) : IGetLatestVersionUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<GetLatestVersionUseCase>.Instance;

        public async Task<Result<PublishedVersion>> GetLatestAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                var version = await getLatest.GetLatestAsync(projectId, ct);

                return version is null
                    ? Result.Fail<PublishedVersion>(new NotFoundError("No published version found."))
                    : Result.Ok(version);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetLatestVersionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}