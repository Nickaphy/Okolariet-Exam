using Application.ErrorMessages;                          
using Application.Helpers;                                  
using Application.InBoundPort.IModdedTemplateUseCases;      
using Application.OutBoundPort.IModdedTemplateRepository;  
using Application.OutBoundPort.IQuestionRepository;        
using FluentResults;                                        
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.ModdedTemplates
{
    public class GetModdedTemplateUseCase(
        IGetModdedTemplateByIdAsync getModdedTemplate,
        IListQuestionsByTemplateAsync listQuestions,
        ILogger<GetModdedTemplateUseCase>? logger = null) : IGetModdedTemplateUseCase
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<GetModdedTemplateUseCase>.Instance;

        public async Task<Result<ModdedTemplateWithQuestions>> GetAsync(Guid moddedTemplateId, CancellationToken ct)
        {
            try
            {
                var moddedTemplate = await getModdedTemplate.GetModdedTemplateByIdAsync(moddedTemplateId, ct);
                if (moddedTemplate is null)
                    return Result.Fail(new NotFoundError("Modded template not found."));

                var questions = await listQuestions.ListQuestionsByTemplateAsync(moddedTemplateId, ct);
                var activeQuestions = questions.Where(q => q.IsActive).OrderBy(q => q.SortOrder).ToList();   
                // soft-deleted questions stay hidden

                return Result.Ok(new ModdedTemplateWithQuestions(moddedTemplate, activeQuestions));
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetModdedTemplateUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}