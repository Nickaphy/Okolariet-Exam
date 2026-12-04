using Application.Commands.ModdedTemplateCommands;          // UpdateModdedTemplateCommand
using Application.ErrorMessages;                            // NotFoundError, BusinessRuleError
using Application.Helpers;                                  // ETags
using Application.InBoundPort.IModdedTemplateUseCases;      // IUpdateModdedTemplateUseCase
using Application.OutBoundPort.IModdedTemplateRepository;   // IGetModdedTemplateByIdAsync, IUpdateModdedTemplateAsync
using Domain.Entities;                                      // ModdedTemplate
using FluentResults;                                        // Result

namespace Application.UseCases.ModdedTemplates
{
    public class UpdateModdedTemplateUseCase(
        IGetModdedTemplateByIdAsync getModdedTemplate,
        IUpdateModdedTemplateAsync updateModdedTemplate) : IUpdateModdedTemplateUseCase
    {
        public async Task<Result<ModdedTemplate>> UpdateAsync(UpdateModdedTemplateCommand cmd, CancellationToken ct)
        {
            try
            {
                var moddedTemplate = await getModdedTemplate.GetModdedTemplateByIdAsync(cmd.ModdedTemplateId, ct);
                if (moddedTemplate is null)
                    return Result.Fail(new NotFoundError("Modded template not found."));
                    // 404

                // Optimistic concurrency: If-Match must carry the ETag from the client's last GET (see ETags).
                // Missing → 428, someone else saved meanwhile → 412.
                if (ETags.Check(ETags.For(moddedTemplate), cmd.IfMatch) is { } stale)
                    return Result.Fail(stale);

                moddedTemplate.Update(cmd.Title, cmd.Appearance?.ToDomain(), cmd.SortOrder, cmd.IdleSeconds);
                await updateModdedTemplate.UpdateModdedTemplateAsync(moddedTemplate, ct);
                return Result.Ok(moddedTemplate);
            }
            catch (ArgumentException ex)
            {
                return Result.Fail(new BusinessRuleError(ex.Message));
                // 422
            }
        }
    }
}