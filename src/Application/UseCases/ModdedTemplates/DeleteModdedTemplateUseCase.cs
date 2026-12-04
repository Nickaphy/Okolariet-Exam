using Application.Commands.ModdedTemplateCommands;          
using Application.ErrorMessages;                            
using Application.InBoundPort.IModdedTemplateUseCases;      
using Application.OutBoundPort.IModdedTemplateRepository;   
using Application.OutBoundPort.IProjectRepository;         
using FluentResults;                                     
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.ModdedTemplates
{
    public class DeleteModdedTemplateUseCase(
        IGetModdedTemplateByIdAsync getModdedTemplate,
        IIsMainModdedTemplateAsync isMainModdedTemplate,
        IIsLinkedFromButtonAsync isLinkedFromButton,
        IDeleteModdedTemplateAsync deleteModdedTemplate,
        ILogger<DeleteModdedTemplateUseCase>? logger = null) : IDeleteModdedTemplateUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<DeleteModdedTemplateUseCase>.Instance;

        public async Task<Result> DeleteAsync(DeleteModdedTemplateCommand cmd, CancellationToken ct)
        {
            try
            {
                var moddedTemplate = await getModdedTemplate.GetModdedTemplateByIdAsync(cmd.ModdedTemplateId, ct);
                if (moddedTemplate is null)
                    return Result.Fail(new NotFoundError("Modded template not found."));

                // The main page and pages linked from a button can't be deleted; the kiosk would be left with a dead end.
                if (await isMainModdedTemplate.IsMainModdedTemplateAsync(moddedTemplate.Id, ct))
                    return Result.Fail(new ConflictError("This is the project's start screen. Choose another start screen first."));

                if (await isLinkedFromButton.IsLinkedFromButtonAsync(moddedTemplate.Id, ct))
                    return Result.Fail(new ConflictError("A button on another modded template leads here. Remove that link first."));

                await deleteModdedTemplate.DeleteModdedTemplateAsync(moddedTemplate, ct);
                return Result.Ok();
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteModdedTemplateUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}