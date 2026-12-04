using Application.ErrorMessages;                          
using Application.InBoundPort.IModdedTemplateUseCases;      
using Application.OutBoundPort.IModdedTemplateRepository;   
using Application.OutBoundPort.IProjectRepository;         
using Domain.Entities;                                     
using FluentResults;                                       
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.ModdedTemplates
{
    public class ListModdedTemplatesUseCase(
        IProjectExistsAsync projectExists,
        IListModdedTemplatesByProjectAsync listModdedTemplates,
        ILogger<ListModdedTemplatesUseCase>? logger = null) : IListModdedTemplatesUseCase
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<ListModdedTemplatesUseCase>.Instance;

        public async Task<Result<IReadOnlyList<ModdedTemplate>>> ListAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                // An unknown project is 404. An EXISTING project with no modded templates is just an empty list.
                if (!await projectExists.ProjectExistsAsync(projectId, ct))
                    return Result.Fail(new NotFoundError("Project not found."));

                var moddedTemplates = await listModdedTemplates.ListModdedTemplatesByProjectAsync(projectId, ct);
                return Result.Ok<IReadOnlyList<ModdedTemplate>>(moddedTemplates.OrderBy(m => m.SortOrder).ToList());   
                // "ordered by sortOrder"
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListModdedTemplatesUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}