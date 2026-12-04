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
    public class CreateQuestionUseCase(
        ITemplateSupportsQuestionsAsync supportsQuestions,
        IAssetExistsAsync assetExists,
        IAddQuestionAsync add,
        ILogger<CreateQuestionUseCase>? logger = null) : ICreateQuestionUseCase
    {
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<CreateQuestionUseCase>.Instance;

        public async Task<Result<Question>> CreateAsync(CreateQuestionCommand cmd, CancellationToken ct)
        {
            try
            {
                //422
                if (!await supportsQuestions.SupportsQuestionsAsync(cmd.ModdedTemplateId, ct))
                    return Result.Fail(new BusinessRuleError("This template does not support questions."));  // 422

                //404
                if (cmd.AssetId is { } assetId && !await assetExists.AssetExistsAsync(assetId, ct))
                    return Result.Fail(new NotFoundError("Asset not found."));

                //domain validation
                var question = Question.Create(cmd.ModdedTemplateId, cmd.Text, cmd.AssetId, cmd.SortOrder);
                await add.AddQuestionAsync(question, ct);
                return Result.Ok(question);
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(CreateQuestionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}