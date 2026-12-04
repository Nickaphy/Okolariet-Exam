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
    public class UpdateQuestionUseCase(
    IGetQuestionByIdAsync getQuestion,
    IAssetExistsAsync assetExists,
    IUpdateQuestionAsync update,
    ILogger<UpdateQuestionUseCase>? logger = null) : IUpdateQuestionUseCase
{
    private readonly ILogger log = logger ?? NullLogger<UpdateQuestionUseCase>.Instance;

    public async Task<Result<Question>> UpdateAsync(UpdateQuestionCommand cmd, CancellationToken ct)
    {
        try
        {
            var question = await getQuestion.GetQuestionByIdAsync(cmd.QuestionId, ct);
            if (question is null || !question.IsActive)
                return Result.Fail(new NotFoundError("Question not found."));

            if (cmd.AssetId is { } assetId && !await assetExists.AssetExistsAsync(assetId, ct))
                return Result.Fail(new NotFoundError("Asset not found."));

            // Optimistic concurrency: If-Match must carry the ETag from the client's last GET (see ETags).
            // Missing = 428, changed meanwhile = 412.
            if (ETags.Check(ETags.For(question), cmd.IfMatch) is { } stale)
                return Result.Fail(stale);

            question.Update(cmd.Text, cmd.AssetId, cmd.SortOrder);
            await update.UpdateQuestionAsync(question, ct);
            return Result.Ok(question);
        }
        catch (DomainException ex)
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(UpdateQuestionUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}
}