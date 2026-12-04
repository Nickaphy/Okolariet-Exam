using Application.ErrorMessages;
using Application.InBoundPort.IUserUsecases;
using Application.OutBoundPort.IUserRepository;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Users;

public class ClearQuizLeaderboardUseCase(
    IClearQuizLeaderboardAsync clearLeaderboard,
    ILogger<ClearQuizLeaderboardUseCase>? logger = null)
    : IClearQuizLeaderboardUseCase
{
    // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
    // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
    private readonly ILogger log = logger ?? NullLogger<ClearQuizLeaderboardUseCase>.Instance;

    public async Task<Result> ClearAsync(
        Guid moddedTemplateId,
        CancellationToken ct)
    {
        try
        {
            // Infrastructure checks existence and clears the saved entries.
            var quizExists = await clearLeaderboard.ClearAsync(
                moddedTemplateId, ct);

            if (!quizExists)
                return Result.Fail(
                    new NotFoundError("Quiz not found."));

            return Result.Ok();
        }
        catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ClearQuizLeaderboardUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}