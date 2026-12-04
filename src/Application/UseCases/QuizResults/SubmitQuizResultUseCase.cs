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
    // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
    // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
    private readonly ILogger log = logger ?? NullLogger<SubmitQuizResultUseCase>.Instance;

    public async Task<Result<SubmittedQuizAnswer>> SubmitAsync(
        SubmitQuizResultCommand command, // recieve the guest selection
        CancellationToken ct)
    {
        try
        {
            // Get the current session  
            var session = await getSession.GetSessionByIdAsync(command.SessionId, ct);

            if (session is null)
                return Result.Fail<SubmittedQuizAnswer>(
                    new NotFoundError("Session not found."));

            // Get the question
            var question = await getQuestion.GetQuestionByIdAsync(command.QuestionId, ct);

            if (question is null)
                return Result.Fail<SubmittedQuizAnswer>(
                    new NotFoundError("Question not found."));

            if (!question.IsActive)
                return Result.Fail<SubmittedQuizAnswer>(
                    new BusinessRuleError("The question is inactive."));

            // does the question belong to the project?
            var belongsToProject = await templateBelongsToProject.BelongsToProjectAsync(
                question.ModdedTemplateId, session.ProjectId, ct);

            if (!belongsToProject)
                return Result.Fail<SubmittedQuizAnswer>(
                    new BusinessRuleError(
                        "The question must belong to the session's project."));

            // Find the selected answer inside the question
            var answer = question.Answers.FirstOrDefault(
                answer => answer.Id == command.AnswerId && answer.IsActive);

            if (answer is null)
                return Result.Fail<SubmittedQuizAnswer>(
                    new BusinessRuleError(
                        "Select an active answer belonging to this question."));

            // Find the single active correct answer before saving.
            var correctAnswers = question.Answers
                .Where(answer => answer.IsActive && answer.IsCorrect)
                .ToList();

            if (correctAnswers.Count != 1)
                return Result.Fail<SubmittedQuizAnswer>(
                    new BusinessRuleError(
                        "The question must have exactly one active correct answer."));

            var correctAnswerId = correctAnswers[0].Id;

            // Create the recorded result in the domain entity
            var quizResult = QuizResult.Create(session.Id, question, answer);

            // save it while preventing duplicate submissions
            if (!await addResult.TryAddAsync(quizResult, ct))
                return Result.Fail<SubmittedQuizAnswer>(
                    new ConflictError(
                        "This session has already answered this question."));

            // Return success to the controller
            return Result.Ok(
                new SubmittedQuizAnswer(quizResult, correctAnswerId));
        }
        catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(SubmitQuizResultUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}