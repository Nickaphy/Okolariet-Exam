using Application.Commands.QuizResultCommands;
using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.QuizResultUseCases;
using Application.Models;
using Application.OutBoundPort.QuestionRepository;
using Application.OutBoundPort.QuizResultRepository;
using Application.OutBoundPort.SessionRepository;
using Application.OutBoundPort.VersionRepository;
using Domain.Entities;
using Domain.Exceptions;
using FluentResults;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.QuizResults;

// Records a guest's answer. The answer is checked against the published version the session plays (not the draft),
// so editing or republishing never changes the score of a guest who is already playing.
public class SubmitQuizResultUseCase(
    IGetSessionByIdAsync getSession,
    IGetVersionAsync getVersion,
    IGetQuestionByIdAsync getQuestion,
    ITryAddQuizResultAsync addResult,
    ILogger<SubmitQuizResultUseCase>? logger = null) : ISubmitQuizResultUseCase
{
    private readonly ILogger log = logger ?? NullLogger<SubmitQuizResultUseCase>.Instance;

    public async Task<Result<SubmittedQuizAnswer>> SubmitAsync(SubmitQuizResultCommand command, CancellationToken ct)
    {
        try
        {
            var session = await getSession.GetSessionByIdAsync(command.SessionId, ct);
            if (session is null)
                return Result.Fail<SubmittedQuizAnswer>(new NotFoundError("Session not found."));

            var version = await getVersion.GetVersionAsync(session.ProjectId, session.VersionNumber, ct);
            if (version is null)
                return Result.Fail<SubmittedQuizAnswer>(new BusinessRuleError("The published version this session plays no longer exists."));

            var question = version.FindQuestion(command.QuestionId);
            if (question is null)
                return Result.Fail<SubmittedQuizAnswer>(
                    new BusinessRuleError("The question is not part of the published version this session plays."));

            if (question.Answers.All(answer => answer.Id != command.AnswerId))
                return Result.Fail<SubmittedQuizAnswer>(new BusinessRuleError("Select an answer belonging to this question."));

            if (version.CorrectAnswerFor(question.Id) is not Guid correctAnswerId)
                return Result.Fail<SubmittedQuizAnswer>(new BusinessRuleError("The question has no correct answer in this version."));

            // The result is stored against the question's row. If staff deleted the whole page after publishing, the row is gone.
            if (await getQuestion.GetQuestionByIdAsync(question.Id, ct) is null)
                return Result.Fail<SubmittedQuizAnswer>(
                    new NotFoundError("The question has been deleted. Publish the exhibition again."));

            var quizResult = QuizResult.Create(session.Id, question.Id, command.AnswerId, command.AnswerId == correctAnswerId);

            if (!await addResult.TryAddAsync(quizResult, ct))
                return Result.Fail<SubmittedQuizAnswer>(new ConflictError("This session has already answered this question."));

            return Result.Ok(new SubmittedQuizAnswer(quizResult, correctAnswerId));
        }
        catch (DomainException ex)
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(SubmitQuizResultUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}
