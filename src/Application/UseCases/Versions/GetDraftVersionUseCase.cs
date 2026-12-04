using Application.ErrorMessages;
using Application.InBoundPort.IVersionUseCases;
using Application.OutBoundPort.IProjectRepository;
using Application.OutBoundPort.IVersionRepository;
using Domain.ValueObjects;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Versions
{
    // Forhåndsvisning: bygger et snapshot af projektets nuværende indhold uden at gemme det.
    // Lader personalet kontrollere resultatet, før der publiceres.
    public class GetDraftVersionUseCase(IGetProjectByIdAsync getProject, IBuildSnapshotAsync build, ILogger<GetDraftVersionUseCase>? logger = null) : IGetDraftVersionUseCase
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<GetDraftVersionUseCase>.Instance;

        public async Task<Result<VersionSnapshot>> GetDraftAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                // Projektet skal findes. Ellers HTTP 404.
                if (await getProject.GetByIdAsync(projectId, ct) is null)
                    return Result.Fail<VersionSnapshot>(new NotFoundError("Project not found."));

                // BuildAsync returnerer enten snapshottet eller en fejl (HTTP 422), hvis projektet ikke kan vises endnu.
                // Resultatet gemmes ikke.
                return await build.BuildAsync(projectId, ct);
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetDraftVersionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}