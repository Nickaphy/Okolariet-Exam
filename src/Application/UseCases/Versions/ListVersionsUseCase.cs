using Application.ErrorMessages;
using Application.InBoundPort.IVersionUseCases;
using Application.OutBoundPort.IProjectRepository;
using Application.OutBoundPort.IVersionRepository;
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Versions
{
    // Returnerer historikken over alle versioner af et projekt, nyeste først.
    public class ListVersionsUseCase(IGetProjectByIdAsync getProject, IListVersionsAsync list, ILogger<ListVersionsUseCase>? logger = null) : IListVersionsUseCase
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<ListVersionsUseCase>.Instance;

        public async Task<Result<IReadOnlyList<PublishedVersion>>> ListAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                // Projektet kontrolleres først. Uden kontrollen ville et ukendt projekt give en tom liste
                // i stedet for HTTP 404, og klienten kunne ikke se forskel på "ingen versioner" og "findes ikke".
                if (await getProject.GetByIdAsync(projectId, ct) is null)
                    return Result.Fail<IReadOnlyList<PublishedVersion>>(new NotFoundError("Project not found."));

                return Result.Ok(await list.ListAsync(projectId, ct));
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListVersionsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}