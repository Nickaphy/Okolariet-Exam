using Application.OutBoundPort.IModdedTemplateRepository;
using Application.OutBoundPort.IAssetRepository;
using Application.OutBoundPort.IQuestionRepository;
using Application.InBoundPort.IQuestionUseCases;
using Domain.Entities;
using FluentResults;
using Application.Commands.QuestionCommands;
using Application.ErrorMessages;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Questions
{
    public class ListQuestionsUseCase(IListQuestionsByTemplateAsync listQuestions, ILogger<ListQuestionsUseCase>? logger = null) : IListQuestionsUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<ListQuestionsUseCase>.Instance;

        public async Task<Result<IReadOnlyList<Question>>> ListAsync(Guid moddedTemplateId, CancellationToken ct)
        {
            try
            {
                var questions = await listQuestions.ListQuestionsByTemplateAsync(moddedTemplateId, ct);
                return Result.Ok<IReadOnlyList<Question>>(questions.Where(q => q.IsActive).ToList());
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListQuestionsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}