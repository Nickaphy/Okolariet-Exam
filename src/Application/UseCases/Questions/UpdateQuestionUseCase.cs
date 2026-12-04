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
    // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
    // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
    private readonly ILogger log = logger ?? NullLogger<UpdateQuestionUseCase>.Instance;

    public async Task<Result<Question>> UpdateAsync(UpdateQuestionCommand cmd, CancellationToken ct)
    {
        try
        {
            // 404
            var question = await getQuestion.GetQuestionByIdAsync(cmd.QuestionId, ct);
            if (question is null || !question.IsActive)
                return Result.Fail(new NotFoundError("Question not found."));

            // 404
            if (cmd.AssetId is { } assetId && !await assetExists.AssetExistsAsync(assetId, ct))
                return Result.Fail(new NotFoundError("Asset not found."));

            // Optimistic concurrency: If-Match must carry the ETag from the client's last GET (see ETags).
            // Missing → 428, someone else saved meanwhile → 412.
            if (ETags.Check(ETags.For(question), cmd.IfMatch) is { } stale)
                return Result.Fail(stale);

            // domain validation
            question.Update(cmd.Text, cmd.AssetId, cmd.SortOrder);
            await update.UpdateQuestionAsync(question, ct);
            return Result.Ok(question);
        }
        catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(UpdateQuestionUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}
}