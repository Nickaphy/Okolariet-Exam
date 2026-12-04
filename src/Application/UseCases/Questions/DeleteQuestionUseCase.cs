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
    public class DeleteQuestionUseCase(
    IGetQuestionByIdAsync getQuestion,
    IUpdateQuestionAsync update,
    ILogger<DeleteQuestionUseCase>? logger = null) : IDeleteQuestionUseCase
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<DeleteQuestionUseCase>.Instance;

        public async Task<Result> DeleteAsync(DeleteQuestionCommand cmd, CancellationToken ct)
        {
            try
            {
                var question = await getQuestion.GetQuestionByIdAsync(cmd.QuestionId, ct);
                if (question is null || !question.IsActive)
                    return Result.Fail(new NotFoundError("Question not found."));

                // soft delete: the row stays, so statistics survive
                question.Deactivate();
                await update.UpdateQuestionAsync(question, ct);
                return Result.Ok();
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteQuestionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}