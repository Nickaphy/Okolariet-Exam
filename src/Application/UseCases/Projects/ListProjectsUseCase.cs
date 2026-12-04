using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.IProjectUseCases;
using Application.OutBoundPort.IProjectRepository;
using Domain.Entities;
using FluentResults;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Projects
{
    // Henter én side af projektlisten (paging). Der er ingen forretningsregler at kontrollere,
    // så use casen sender blot sidenummer og sidestørrelse videre til databasen.
    // PagedList indeholder projekterne på siden samt sidenummer, sidestørrelse og samlet antal.
    public class ListProjectsUseCase(IListProjectsAsync list, ILogger<ListProjectsUseCase>? logger = null) : IListProjectsUseCase
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<ListProjectsUseCase>.Instance;

        public async Task<Result<PagedList<Project>>> ListAsync(int page, int pageSize, CancellationToken ct)
        {
            try
            {
                return Result.Ok(await list.ListAsync(page, pageSize, ct));
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListProjectsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}