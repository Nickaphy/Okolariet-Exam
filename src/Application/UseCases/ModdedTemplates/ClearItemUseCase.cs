using Application.Commands.ModdedTemplateCommands;          
using Application.ErrorMessages;                            
using Application.InBoundPort.IModdedTemplateUseCases;      
using Application.OutBoundPort.IModdedTemplateRepository;   
using FluentResults;                                        
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.ModdedTemplates
{
    public class ClearItemUseCase(
        IGetModdedTemplateByIdAsync getModdedTemplate,
        IUpdateModdedTemplateAsync updateModdedTemplate,
        ILogger<ClearItemUseCase>? logger = null) : IClearItemUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<ClearItemUseCase>.Instance;

        public async Task<Result> ClearItemAsync(ClearItemCommand cmd, CancellationToken ct)
        {
            try
            {
                var moddedTemplate = await getModdedTemplate.GetModdedTemplateByIdAsync(cmd.ModdedTemplateId, ct);
                if (moddedTemplate is null)
                    return Result.Fail(new NotFoundError("Modded template not found."));

                moddedTemplate.ClearItem(cmd.SlotKey);   

                await updateModdedTemplate.UpdateModdedTemplateAsync(moddedTemplate, ct);
                return Result.Ok();
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ClearItemUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}