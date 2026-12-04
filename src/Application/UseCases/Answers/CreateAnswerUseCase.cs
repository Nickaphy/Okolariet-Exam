using Application.OutBoundPort.IModdedTemplateRepository;
using Application.OutBoundPort.IAssetRepository;
using Application.OutBoundPort.IQuestionRepository;
using Application.InBoundPort.IAnswerUseCases;
using Domain.Entities;
using FluentResults;
using Application.Commands.AnswerCommands;
using Application.ErrorMessages;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Answers
{
    public class CreateAnswerUseCase(
    IGetQuestionByIdAsync getQuestion,
    IAssetExistsAsync assetExists,
    IUpdateQuestionAsync update,
    ILogger<CreateAnswerUseCase>? logger = null) : ICreateAnswerUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<CreateAnswerUseCase>.Instance;

        public async Task<Result<Answer>> CreateAsync(CreateAnswerCommand cmd, CancellationToken ct)
        {
            try
            {
                var question = await getQuestion.GetQuestionByIdAsync(cmd.QuestionId, ct);
                if (question is null || !question.IsActive)
                    return Result.Fail(new NotFoundError("Question not found."));

                if (cmd.AssetId is { } assetId && !await assetExists.AssetExistsAsync(assetId, ct))
                    return Result.Fail(new NotFoundError("Asset not found."));

                var answer = question.AddAnswer(cmd.Text, cmd.IsCorrect, cmd.AssetId, cmd.SortOrder);
                await update.UpdateQuestionAsync(question, ct);   // saves the question and the new answer
                return Result.Ok(answer);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(CreateAnswerUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}