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
        private readonly ILogger log = logger ?? NullLogger<ListModdedTemplatesUseCase>.Instance;

        public async Task<Result<IReadOnlyList<ModdedTemplate>>> ListAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                // Unknown project = 404; an existing project with no pages is just an empty list.
                if (!await projectExists.ProjectExistsAsync(projectId, ct))
                    return Result.Fail(new NotFoundError("Project not found."));

                var moddedTemplates = await listModdedTemplates.ListModdedTemplatesByProjectAsync(projectId, ct);
                return Result.Ok<IReadOnlyList<ModdedTemplate>>(moddedTemplates.OrderBy(m => m.SortOrder).ToList());   
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListModdedTemplatesUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}