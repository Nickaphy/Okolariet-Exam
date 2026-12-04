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
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<ListQuestionsUseCase>.Instance;

        public async Task<Result<IReadOnlyList<Question>>> ListAsync(Guid moddedTemplateId, CancellationToken ct)
        {
            try
            {
                var questions = await listQuestions.ListQuestionsByTemplateAsync(moddedTemplateId, ct);
                return Result.Ok<IReadOnlyList<Question>>(questions.Where(q => q.IsActive).ToList());
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListQuestionsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}