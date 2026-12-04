using Application.ErrorMessages;
using Application.InBoundPort.IUserUsecases;
using Application.OutBoundPort.IUserRepository;
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Users;

public class GetUserUseCase(
    IGetUserByIdAsync getUser,
    ILogger<GetUserUseCase>? logger = null) : IGetUserUseCase
{
    // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
    // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
    private readonly ILogger log = logger ?? NullLogger<GetUserUseCase>.Instance;

    public async Task<Result<User>> GetAsync(
        Guid userId,
        CancellationToken ct)
    {
        try
        {
            // The retrieve the leaderboard entry from infrastructure
            var user = await getUser.GetByIdAsync(userId, ct);

            if (user is null)
                return Result.Fail<User>(
                    new NotFoundError("Saved score not found."));

            // Return the retrieved leaderboard entry with HTTP 200 OK.
            return Result.Ok(user);
        }
        catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetUserUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}