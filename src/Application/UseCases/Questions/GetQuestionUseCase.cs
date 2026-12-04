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
    public class GetQuestionUseCase(IGetQuestionByIdAsync getQuestion, ILogger<GetQuestionUseCase>? logger = null) : IGetQuestionUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<GetQuestionUseCase>.Instance;

        public async Task<Result<Question>> GetAsync(Guid id, CancellationToken ct)
        {
            try
            {
                var question = await getQuestion.GetQuestionByIdAsync(id, ct);
                if (question is null || !question.IsActive)
                    return Result.Fail(new NotFoundError("Question not found."));

                return Result.Ok(question);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetQuestionUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}