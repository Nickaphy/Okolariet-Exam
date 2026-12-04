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
    // Opdaterer navn, startskærm og udseende på et projekt.
    // Afhængigheder: getById finder projektet, belongs kontrollerer at startskærmen tilhører projektet,
    // og update gemmer ændringerne.
    public class UpdateProjectUseCase(
        IGetProjectByIdAsync getById,
        IModdedTemplateBelongsToProjectAsync belongs,
        IUpdateProjectAsync update,
        ILogger<UpdateProjectUseCase>? logger = null) : IUpdateProjectUseCase
    {
        // Unexpected errors (e.g. the database is down) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out; in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<UpdateProjectUseCase>.Instance;

        public async Task<Result<Project>> UpdateAsync(UpdateProjectCommand cmd, CancellationToken ct)
        {
            try
            {
                // Projektet skal findes. Ellers HTTP 404.
                var project = await getById.GetByIdAsync(cmd.Id, ct);
                if (project is null) return Result.Fail<Project>(new NotFoundError("Project not found."));

                // Optimistic concurrency: klienten skal sende den ETag, den fik ved sit seneste GET.
                // Mangler den: HTTP 428. Passer den ikke (en anden har gemt imens): HTTP 412.
                if (ETags.Check(ETags.For(project), cmd.IfMatch) is { } stale)
                    return Result.Fail<Project>(stale);

                // Er der valgt en startskærm, skal den tilhøre dette projekt. Ellers kunne man vælge en
                // skærm fra en anden udstilling. Fejl giver HTTP 422.
                // "is Guid templateId" kontrollerer, at værdien ikke er null, og pakker den ud
                // i variablen templateId. "!" foran betyder "ikke".
                if (cmd.MainModdedTemplateId is Guid templateId
                    && !await belongs.BelongsToProjectAsync(templateId, project.Id, ct))
                    return Result.Fail<Project>(new BusinessRuleError("mainModdedTemplateId must belong to this project."));

                // Opdater domæneobjektet. Navnet valideres igen i Update.
                project.Update(cmd.Name, cmd.MainModdedTemplateId, cmd.Appearance);

                // Gem og returnér det opdaterede projekt.
                await update.UpdateAsync(project, ct);
                return Result.Ok(project);
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(UpdateProjectUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}