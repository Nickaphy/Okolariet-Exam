using Application.ErrorMessages;
using Application.InBoundPort.IUserUsecases;
using Application.OutBoundPort.IUserRepository;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Users;

public class DeleteUserUseCase(
    IDeleteUserAsync deleteUser,
    ILogger<DeleteUserUseCase>? logger = null) : IDeleteUserUseCase
{
    // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
    // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
    private readonly ILogger log = logger ?? NullLogger<DeleteUserUseCase>.Instance;

    public async Task<Result> DeleteAsync(
        Guid userId,
        CancellationToken ct)
    {
        try
        {
            // The adapter reports whether an entry was actually deleted.
            var deleted = await deleteUser.DeleteAsync(userId, ct);

            if (!deleted)
                return Result.Fail(
                    new NotFoundError("Saved score not found."));

            return Result.Ok();
        }
        catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteUserUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}