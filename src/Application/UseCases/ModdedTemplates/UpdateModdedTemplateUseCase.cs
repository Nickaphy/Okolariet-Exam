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
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<UpdateModdedTemplateUseCase>.Instance;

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
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(UpdateModdedTemplateUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}