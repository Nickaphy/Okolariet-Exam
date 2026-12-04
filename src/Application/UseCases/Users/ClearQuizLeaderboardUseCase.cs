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
    private readonly ILogger log = logger ?? NullLogger<ClearQuizLeaderboardUseCase>.Instance;

    public async Task<Result> ClearAsync(
        Guid moddedTemplateId,
        CancellationToken ct)
    {
        try
        {
            var quizExists = await clearLeaderboard.ClearAsync(
                moddedTemplateId, ct);

            if (!quizExists)
                return Result.Fail(
                    new NotFoundError("Quiz not found."));

            return Result.Ok();
        }
        catch (DomainException ex)
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ClearQuizLeaderboardUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}