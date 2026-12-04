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
    // Henter den seneste publicerede version af et projekt. Kaldes af kiosken.
    public class GetLatestVersionUseCase(IGetLatestVersionAsync getLatest, ILogger<GetLatestVersionUseCase>? logger = null) : IGetLatestVersionUseCase
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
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
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetLatestVersionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}