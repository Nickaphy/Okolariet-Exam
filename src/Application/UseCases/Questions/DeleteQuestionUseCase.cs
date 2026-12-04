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
        private readonly ILogger log = logger ?? NullLogger<DeleteQuestionUseCase>.Instance;

        public async Task<Result> DeleteAsync(DeleteQuestionCommand cmd, CancellationToken ct)
        {
            try
            {
                var question = await getQuestion.GetQuestionByIdAsync(cmd.QuestionId, ct);
                if (question is null || !question.IsActive)
                    return Result.Fail(new NotFoundError("Question not found."));

                // Soft delete: the row stays so statistics survive.
                question.Deactivate();
                await update.UpdateQuestionAsync(question, ct);
                return Result.Ok();
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteQuestionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}