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
                // Soft-deleted questions stay hidden.

                return Result.Ok(new ModdedTemplateWithQuestions(moddedTemplate, activeQuestions));
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetModdedTemplateUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}