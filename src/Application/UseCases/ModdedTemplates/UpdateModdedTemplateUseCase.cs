using Application.Commands.ModdedTemplateCommands;        
using Application.ErrorMessages;                          
using Application.Helpers;                               
using Application.InBoundPort.IModdedTemplateUseCases;     
using Application.OutBoundPort.IModdedTemplateRepository;  
using Domain.Entities;                                    
using FluentResults;                                     
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.ModdedTemplates
{
    public class UpdateModdedTemplateUseCase(
        IGetModdedTemplateByIdAsync getModdedTemplate,
        IUpdateModdedTemplateAsync updateModdedTemplate,
        ILogger<UpdateModdedTemplateUseCase>? logger = null) : IUpdateModdedTemplateUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<UpdateModdedTemplateUseCase>.Instance;

        public async Task<Result<ModdedTemplate>> UpdateAsync(UpdateModdedTemplateCommand cmd, CancellationToken ct)
        {
            try
            {
                var moddedTemplate = await getModdedTemplate.GetModdedTemplateByIdAsync(cmd.ModdedTemplateId, ct);
                if (moddedTemplate is null)
                    return Result.Fail(new NotFoundError("Modded template not found."));

                // Optimistic concurrency: If-Match must carry the ETag from the client's last GET (see ETags).
                // Missing = 428, changed meanwhile = 412.
                if (ETags.Check(ETags.For(moddedTemplate), cmd.IfMatch) is { } stale)
                    return Result.Fail(stale);

                moddedTemplate.Update(cmd.Title, cmd.Appearance?.ToDomain(), cmd.SortOrder, cmd.IdleSeconds);
                await updateModdedTemplate.UpdateModdedTemplateAsync(moddedTemplate, ct);
                return Result.Ok(moddedTemplate);
            }
            catch (ConcurrencyException)   // saved by someone else between our ETag check and our save
            {
                return Result.Fail(new PreconditionFailedError("It was changed by someone else. Reload and retry."));
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(UpdateModdedTemplateUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}