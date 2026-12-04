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
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<DeleteModdedTemplateUseCase>.Instance;

        public async Task<Result> DeleteAsync(DeleteModdedTemplateCommand cmd, CancellationToken ct)
        {
            try
            {
                var moddedTemplate = await getModdedTemplate.GetModdedTemplateByIdAsync(cmd.ModdedTemplateId, ct);
                if (moddedTemplate is null)
                    return Result.Fail(new NotFoundError("Modded template not found."));
                    // 404

                // Both checks come from the remarks on DeleteModdedTemplate in Output.cs.
                // Without them the kiosk would have a start screen or a button that leads nowhere.
                if (await isMainModdedTemplate.IsMainModdedTemplateAsync(moddedTemplate.Id, ct))
                    return Result.Fail(new ConflictError("This is the project's start screen. Choose another start screen first."));
                    // 409

                if (await isLinkedFromButton.IsLinkedFromButtonAsync(moddedTemplate.Id, ct))
                    return Result.Fail(new ConflictError("A button on another modded template leads here. Remove that link first."));
                    // 409

                await deleteModdedTemplate.DeleteModdedTemplateAsync(moddedTemplate, ct);
                return Result.Ok();
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteModdedTemplateUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}