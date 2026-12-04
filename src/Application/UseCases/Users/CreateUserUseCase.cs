using System.Globalization;
using Application.Commands.UserCommands;
using Application.ErrorMessages;
using Application.InBoundPort.IUserUsecases;
using Application.OutBoundPort.IModdedTemplateRepository;
using Application.OutBoundPort.INicknameWordRepository;
using Application.OutBoundPort.IQuestionRepository;
using Application.OutBoundPort.IQuizResultRepository;
using Application.OutBoundPort.ISessionRepository;
using Application.OutBoundPort.IUserRepository;
using Domain.Entities;
using Domain.ValueObjects;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Users;

public class CreateUserUseCase(
    ICreateUserAsync createUser,
    IGetAsync getWord,
    IGetSessionByIdAsync getSession,
    ITemplateBelongsToProjectAsync templateBelongsToProject,
    IListQuestionsByTemplateAsync listQuestions,
    IListQuizResultsBySessionAsync listResults,
    ILogger<CreateUserUseCase>? logger = null) : ICreateUserUseCase
{
    private readonly ILogger log = logger ?? NullLogger<CreateUserUseCase>.Instance;

    public async Task<Result<User>> PostUserAsync(
        CreateUserCommand command,
        CancellationToken ct)
    {
        try
        {
            if (command.FirstWordId == command.SecondWordId)
                return Result.Fail<User>(
                    new BusinessRuleError("Choose two different nickname words."));

            if (command.Number < 0 || command.Number > 99)
                return Result.Fail<User>(
                    new BusinessRuleError("The nickname number must be 0 to 99."));

            var firstWord = await getWord.GetAsync(command.FirstWordId, ct);
            var secondWord = await getWord.GetAsync(command.SecondWordId, ct);

            if (firstWord is null || secondWord is null ||
                !firstWord.IsActive || !secondWord.IsActive)
            {
                return Result.Fail<User>(
                    new BusinessRuleError("Choose two active approved words."));
            }

            var textInfo = CultureInfo.GetCultureInfo("da-DK").TextInfo;

            var nickname = textInfo.ToTitleCase(firstWord.Text)
                + textInfo.ToTitleCase(secondWord.Text)
                + command.Number.ToString(CultureInfo.InvariantCulture);

            var session = await getSession.GetSessionByIdAsync(command.SessionId, ct);

            if (session is null)
                return Result.Fail<User>(
                    new NotFoundError("Session not found."));

            var belongsToProject =
                await templateBelongsToProject.BelongsToProjectAsync(
                    command.ModdedTemplateId, session.ProjectId, ct);

            if (!belongsToProject)
                return Result.Fail<User>(
                    new BusinessRuleError(
                        "The quiz must belong to the session's project."));

            var questions = await listQuestions.ListQuestionsByTemplateAsync(
                command.ModdedTemplateId, ct);

            var questionIds = questions
                .Where(question => question.IsActive)
                .Select(question => question.Id)
                .ToHashSet();

            if (questionIds.Count == 0)
                return Result.Fail<User>(
                    new BusinessRuleError("The quiz has no active questions."));

            var results = await listResults.ListBySessionAsync(session.Id, ct);

            var quizResults = results
                .Where(result => questionIds.Contains(result.QuestionId))
                .ToList();

            var answeredCount = quizResults
                .Select(result => result.QuestionId)
                .Distinct()
                .Count();

            if (answeredCount != questionIds.Count)
                return Result.Fail<User>(
                    new BusinessRuleError(
                        "Answer every question before saving your score."));

            var correctCount = quizResults
                .Where(result => result.IsCorrect)
                .Select(result => result.QuestionId)
                .Distinct()
                .Count();

            var score = new Score(correctCount, questionIds.Count);

            var user = User.Create(
                nickname,
                command.ModdedTemplateId,
                session.Id,
                score);

            // One score per session and quiz; the unique index decides, also for simultaneous saves (the adapter returns false instead of throwing).
            if (!await createUser.CreateUserAsync(user, ct))
                return Result.Fail<User>(
                    new ConflictError(
                        "This session has already saved a score for this quiz."));

            return Result.Ok(user);
        }
        catch (DomainException ex)
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(CreateUserUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}
