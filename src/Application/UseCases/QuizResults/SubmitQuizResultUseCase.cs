using Application.Commands.QuizResultCommands;
using Application.ErrorMessages;
using Application.InBoundPort.IQuizResultUseCases;
using Application.OutBoundPort.IModdedTemplateRepository;
using Application.OutBoundPort.IQuestionRepository;
using Application.OutBoundPort.IQuizResultRepository;
using Application.OutBoundPort.ISessionRepository;
using Domain.Entities;
using Application;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.QuizResults;

public class SubmitQuizResultUseCase(
    IGetSessionByIdAsync getSession,
    IGetQuestionByIdAsync getQuestion,
    ITemplateBelongsToProjectAsync templateBelongsToProject,
    ITryAddQuizResultAsync addResult,
    ILogger<SubmitQuizResultUseCase>? logger = null) : ISubmitQuizResultUseCase
{
    private readonly ILogger log = logger ?? NullLogger<SubmitQuizResultUseCase>.Instance;

    public async Task<Result<SubmittedQuizAnswer>> SubmitAsync(
        SubmitQuizResultCommand command,
        CancellationToken ct)
    {
        try
        {
            var session = await getSession.GetSessionByIdAsync(command.SessionId, ct);

            if (session is null)
                return Result.Fail<SubmittedQuizAnswer>(
                    new NotFoundError("Session not found."));

            var question = await getQuestion.GetQuestionByIdAsync(command.QuestionId, ct);

            if (question is null)
                return Result.Fail<SubmittedQuizAnswer>(
                    new NotFoundError("Question not found."));

            if (!question.IsActive)
                return Result.Fail<SubmittedQuizAnswer>(
                    new BusinessRuleError("The question is inactive."));

            var belongsToProject = await templateBelongsToProject.BelongsToProjectAsync(
                question.ModdedTemplateId, session.ProjectId, ct);

            if (!belongsToProject)
                return Result.Fail<SubmittedQuizAnswer>(
                    new BusinessRuleError(
                        "The question must belong to the session's project."));

            var answer = question.Answers.FirstOrDefault(
                answer => answer.Id == command.AnswerId && answer.IsActive);

            if (answer is null)
                return Result.Fail<SubmittedQuizAnswer>(
                    new BusinessRuleError(
                        "Select an active answer belonging to this question."));

            var correctAnswers = question.Answers
                .Where(answer => answer.IsActive && answer.IsCorrect)
                .ToList();

            if (correctAnswers.Count != 1)
                return Result.Fail<SubmittedQuizAnswer>(
                    new BusinessRuleError(
                        "The question must have exactly one active correct answer."));

            var correctAnswerId = correctAnswers[0].Id;

            var quizResult = QuizResult.Create(session.Id, question, answer);

            if (!await addResult.TryAddAsync(quizResult, ct))
                return Result.Fail<SubmittedQuizAnswer>(
                    new ConflictError(
                        "This session has already answered this question."));

            return Result.Ok(
                new SubmittedQuizAnswer(quizResult, correctAnswerId));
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