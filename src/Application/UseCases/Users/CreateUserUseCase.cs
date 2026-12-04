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

// Creates a saved leaderboard entry for a completed quiz.
// Implements the inbound port that UserController calls.

// The constructor receives the outbound ports through dependency injection.
// Infrastructure supplies their implementations for retrieving and saving
public class CreateUserUseCase(
    ICreateUserAsync createUser, // Save the leaderboard entry
    IGetAsync getWord, // Retrieve the approved nickname
    IGetSessionByIdAsync getSession, // Retrieve the session
    ITemplateBelongsToProjectAsync templateBelongsToProject,
    IListQuestionsByTemplateAsync listQuestions,
    IListQuizResultsBySessionAsync listResults,
    ILogger<CreateUserUseCase>? logger = null) : ICreateUserUseCase
{
    // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
    // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
    private readonly ILogger log = logger ?? NullLogger<CreateUserUseCase>.Instance;

    public async Task<Result<User>> PostUserAsync(
        CreateUserCommand command,
        CancellationToken ct)
    {
        try
        {
            // 1. Validate the selected words and build the nickname.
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

            // 2. Find the session and check the quiz's project.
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

            // 3. Retrieve the quiz questions and the session's results.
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

            // 4. Check completion and calculate the score.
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

            // 5. Create and save the leaderboard entry.
            var user = User.Create(
                nickname,
                command.ModdedTemplateId,
                session.Id,
                score);

            // One score per session and quiz. The database's unique index decides, also when two saves
            // arrive at the same moment: the adapter then returns false instead of throwing (see CreateUserAdapter).
            if (!await createUser.CreateUserAsync(user, ct))
                return Result.Fail<User>(
                    new ConflictError(
                        "This session has already saved a score for this quiz."));

            return Result.Ok(user);
        }
        catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(CreateUserUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}
