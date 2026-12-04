using Application.Commands.ModdedTemplateCommands;         
using Application.ErrorMessages;                           
using Application.InBoundPort.IModdedTemplateUseCases;      
using Application.OutBoundPort.IModdedTemplateRepository;   
using Application.OutBoundPort.IProjectRepository;         
using Application.OutBoundPort.ITemplateRepository;         
using Domain.Entities;                                   
using FluentResults;                                      
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.ModdedTemplates
{
    public class CreateModdedTemplateUseCase(
        IProjectExistsAsync projectExists,
        IGetTemplateByTypeAsync getTemplate,
        IAddModdedTemplateAsync addModdedTemplate,
        ILogger<CreateModdedTemplateUseCase>? logger = null) : ICreateModdedTemplateUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<CreateModdedTemplateUseCase>.Instance;

        public async Task<Result<ModdedTemplate>> CreateAsync(CreateModdedTemplateCommand cmd, CancellationToken ct)
        {
            try
            {
                if (!await projectExists.ProjectExistsAsync(cmd.ProjectId, ct))
                    return Result.Fail(new NotFoundError("Project not found."));

                var template = await getTemplate.GetTemplateByTypeAsync(cmd.TemplateType, ct);
                if (template is null)
                    return Result.Fail(new BusinessRuleError($"Unknown template type '{cmd.TemplateType}'."));

                var moddedTemplate = ModdedTemplate.Create(cmd.ProjectId, template, cmd.Title, cmd.Appearance?.ToDomain(), cmd.SortOrder, cmd.IdleSeconds);
                await addModdedTemplate.AddModdedTemplateAsync(moddedTemplate, ct);
                return Result.Ok(moddedTemplate);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(CreateModdedTemplateUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}