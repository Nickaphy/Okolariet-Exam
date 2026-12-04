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
        private readonly ILogger log = logger ?? NullLogger<CreateQuestionUseCase>.Instance;

        public async Task<Result<Question>> CreateAsync(CreateQuestionCommand cmd, CancellationToken ct)
        {
            try
            {
                if (!await supportsQuestions.SupportsQuestionsAsync(cmd.ModdedTemplateId, ct))
                    return Result.Fail(new BusinessRuleError("This template does not support questions."));

                if (cmd.AssetId is { } assetId && !await assetExists.AssetExistsAsync(assetId, ct))
                    return Result.Fail(new NotFoundError("Asset not found."));

                if (!await assetExists.AllExistAsync(cmd.Answers, ct))
                    return Result.Fail(new NotFoundError("Asset not found."));

                var question = Question.Create(cmd.ModdedTemplateId, cmd.Text, cmd.AssetId, cmd.SortOrder);
                if (cmd.Answers is not null)
                    question.ReplaceAnswers(cmd.Answers);
                await add.AddQuestionAsync(question, ct);
                return Result.Ok(question);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(CreateQuestionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}