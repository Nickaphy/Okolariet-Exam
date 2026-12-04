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
        private readonly ILogger log = logger ?? NullLogger<DeleteProjectUseCase>.Instance;

        public async Task<Result> DeleteAsync(DeleteProjectCommand cmd, CancellationToken ct)
        {
            try
            {
                // Check first, so deleting something that doesn't exist gives 404.
                var project = await getById.GetByIdAsync(cmd.Id, ct);
                if (project is null) return Result.Fail(new NotFoundError("Project not found."));
                // Pages and versions are removed by cascade delete (see Infrastructure).
                await delete.DeleteAsync(project, ct);
                return Result.Ok();
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteProjectUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}