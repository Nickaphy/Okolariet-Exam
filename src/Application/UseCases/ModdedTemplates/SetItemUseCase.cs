using Application.Commands.ModdedTemplateCommands;         
using Application.ErrorMessages;                        
using Application.Helpers;                                
using Application.InBoundPort.IModdedTemplateUseCases;   
using Application.OutBoundPort.IAssetRepository;           
using Application.OutBoundPort.IModdedTemplateRepository;  
using Application.OutBoundPort.ITemplateRepository;       
using Domain.Entities;                                     
using FluentResults;                                        
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.ModdedTemplates
{
    public class SetItemUseCase(
        IGetModdedTemplateByIdAsync getModdedTemplate,
        IGetTemplateByTypeAsync getTemplate,
        IGetAssetByIdAsync getAsset,
        IUpdateModdedTemplateAsync updateModdedTemplate,
        ILogger<SetItemUseCase>? logger = null) : ISetItemUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<SetItemUseCase>.Instance;

        public async Task<Result<SetItemResult>> SetItemAsync(SetItemCommand cmd, CancellationToken ct)
        {
            try
            {
                var moddedTemplate = await getModdedTemplate.GetModdedTemplateByIdAsync(cmd.ModdedTemplateId, ct);
                if (moddedTemplate is null)
                    return Result.Fail(new NotFoundError("Modded template not found."));

                var template = await getTemplate.GetTemplateByTypeAsync(moddedTemplate.TemplateType, ct);
                if (template is null)   // only if a template was removed from the catalog
                    return Result.Fail(new UnexpectedError($"Template '{moddedTemplate.TemplateType}' no longer exists."));

                Asset? asset = null;
                if (cmd.AssetId is { } assetId)
                {
                    asset = await getAsset.GetAssetByIdAsync(assetId, ct);
                    if (asset is null)
                        return Result.Fail(new NotFoundError("Asset not found."));
                }

                // The button's target must exist and be in the same project.
                if (cmd.TargetModdedTemplateId is { } targetId)
                {
                    var target = await getModdedTemplate.GetModdedTemplateByIdAsync(targetId, ct);
                    if (target is null || target.ProjectId != moddedTemplate.ProjectId)
                        return Result.Fail(new BusinessRuleError("A button must lead to a modded template in the same project."));
                }

                // Ask before changing anything: empty slot = create (201), otherwise replace (200).
                var created = moddedTemplate.FindItem(cmd.SlotKey) is null;

                var item = moddedTemplate.SetItem(template, cmd.SlotKey, cmd.Text, asset, cmd.TargetModdedTemplateId);
                await updateModdedTemplate.UpdateModdedTemplateAsync(moddedTemplate, ct);

                return Result.Ok(new SetItemResult(item, created));
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(SetItemUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}