using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Application.Commands.ProjectCommands;
using Application.ErrorMessages;
using Application.InBoundPort.IProjectUseCases;
using Application.OutBoundPort.IProjectRepository;
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;

namespace Application.UseCases.Projects
{
    public class CreateProjectUseCase(IAddProjectAsync add, ILogger<CreateProjectUseCase>? logger = null) : ICreateProjectUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<CreateProjectUseCase>.Instance;

        public async Task<Result<Project>> CreateAsync(CreateProjectCommand cmd, CancellationToken ct)
        {
            try
            {
                // A new project has no pages yet, so it can't have a start page.
                if (cmd.MainModdedTemplateId is not null)
                    return Result.Fail<Project>(new BusinessRuleError("A new project has no modded templates yet."));

                var project = Project.Create(cmd.Name, cmd.Appearance);

                await add.AddAsync(project, ct);
                return Result.Ok(project);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(CreateProjectUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}