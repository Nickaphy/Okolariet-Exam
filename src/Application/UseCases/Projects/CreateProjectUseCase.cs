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
    // Opretter et projekt. Use casen styrer rækkefølgen af trin og kontrollerer reglerne.
    // IAddProjectAsync leveres via dependency injection (primær konstruktør).
    public class CreateProjectUseCase(IAddProjectAsync add, ILogger<CreateProjectUseCase>? logger = null) : ICreateProjectUseCase
    {
        // Unexpected errors (e.g. the database is down) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out; in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<CreateProjectUseCase>.Instance;

        public async Task<Result<Project>> CreateAsync(CreateProjectCommand cmd, CancellationToken ct)
        {
            try
            {
                // Regel: et nyt projekt har endnu ingen skærme og kan derfor ikke have en startskærm.
                // Fejlen (BusinessRuleError) bliver til HTTP 422 i controlleren.
                if (cmd.MainModdedTemplateId is not null)
                    return Result.Fail<Project>(new BusinessRuleError("A new project has no modded templates yet."));

                // Project.Create validerer navnet og kaster en ValidationException, hvis det er ugyldigt.
                var project = Project.Create(cmd.Name, cmd.Appearance);

                await add.AddAsync(project, ct);
                return Result.Ok(project);
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(CreateProjectUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}