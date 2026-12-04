using Application.Commands.ProjectCommands;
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
    public class DeleteProjectUseCase(IGetProjectByIdAsync getById, IDeleteProjectAsync delete, ILogger<DeleteProjectUseCase>? logger = null) : IDeleteProjectUseCase
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<DeleteProjectUseCase>.Instance;

        public async Task<Result> DeleteAsync(DeleteProjectCommand cmd, CancellationToken ct)
        {
            try
            {
                // Projektet kontrolleres først, så sletning af noget, der ikke findes, giver HTTP 404
                // i stedet for at lykkes uden at gøre noget.
                var project = await getById.GetByIdAsync(cmd.Id, ct);
                if (project is null) return Result.Fail(new NotFoundError("Project not found."));
                // Skærme, versioner og andet, der hører til projektet, slettes også.
                // Det sker via cascade delete i databasen og konfigureres i Infrastructure.
                await delete.DeleteAsync(project, ct);
                return Result.Ok();
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteProjectUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}