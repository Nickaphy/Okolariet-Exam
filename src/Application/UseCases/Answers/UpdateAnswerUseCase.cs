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
    public class UpdateAnswerUseCase(
    IGetQuestionByAnswerIdAsync getQuestionByAnswer,
    IAssetExistsAsync assetExists,
    IUpdateQuestionAsync update,
    ILogger<UpdateAnswerUseCase>? logger = null) : IUpdateAnswerUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<UpdateAnswerUseCase>.Instance;

        public async Task<Result<Answer>> UpdateAsync(UpdateAnswerCommand cmd, CancellationToken ct)
        {
            try
            {
                var question = await getQuestionByAnswer.GetQuestionByAnswerIdAsync(cmd.AnswerId, ct);
                var answer = question?.Answers.FirstOrDefault(a => a.Id == cmd.AnswerId && a.IsActive);
                if (question is null || answer is null)
                    return Result.Fail(new NotFoundError("Answer not found."));

                if (cmd.AssetId is { } assetId && !await assetExists.AssetExistsAsync(assetId, ct))
                    return Result.Fail(new NotFoundError("Asset not found."));

                answer.Update(cmd.Text, cmd.IsCorrect, cmd.AssetId, cmd.SortOrder);
                await update.UpdateQuestionAsync(question, ct);
                return Result.Ok(answer);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(UpdateAnswerUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}