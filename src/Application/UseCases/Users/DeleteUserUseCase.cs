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
    private readonly ILogger log = logger ?? NullLogger<DeleteUserUseCase>.Instance;

    public async Task<Result> DeleteAsync(
        Guid userId,
        CancellationToken ct)
    {
        try
        {
            var deleted = await deleteUser.DeleteAsync(userId, ct);

            if (!deleted)
                return Result.Fail(
                    new NotFoundError("Saved score not found."));

            return Result.Ok();
        }
        catch (DomainException ex)
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteUserUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}