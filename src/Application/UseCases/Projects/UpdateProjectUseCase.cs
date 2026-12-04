using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Application.Commands.ProjectCommands;
using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.IProjectUseCases;
using Application.OutBoundPort.IProjectRepository;
using Domain.Entities;
using FluentResults;
using Domain.Exceptions;

namespace Application.UseCases.Projects
{
    public class UpdateProjectUseCase(
        IGetProjectByIdAsync getById,
        IModdedTemplateBelongsToProjectAsync belongs,
        IUpdateProjectAsync update,
        ILogger<UpdateProjectUseCase>? logger = null) : IUpdateProjectUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<UpdateProjectUseCase>.Instance;

        public async Task<Result<Project>> UpdateAsync(UpdateProjectCommand cmd, CancellationToken ct)
        {
            try
            {
                var project = await getById.GetByIdAsync(cmd.Id, ct);
                if (project is null) return Result.Fail<Project>(new NotFoundError("Project not found."));

                // Optimistic concurrency: If-Match must carry the ETag from the client's last GET (see ETags).
                // Missing = 428, changed meanwhile = 412.
                if (ETags.Check(ETags.For(project), cmd.IfMatch) is { } stale)
                    return Result.Fail<Project>(stale);

                // The start page must belong to this project.
                if (cmd.MainModdedTemplateId is Guid templateId
                    && !await belongs.BelongsToProjectAsync(templateId, project.Id, ct))
                    return Result.Fail<Project>(new BusinessRuleError("mainModdedTemplateId must belong to this project."));

                project.Update(cmd.Name, cmd.MainModdedTemplateId, cmd.Appearance);

                await update.UpdateAsync(project, ct);
                return Result.Ok(project);
            }
            catch (ConcurrencyException)   // saved by someone else between our ETag check and our save
            {
                return Result.Fail(new PreconditionFailedError("It was changed by someone else. Reload and retry."));
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(UpdateProjectUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}