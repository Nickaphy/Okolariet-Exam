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
    private readonly ILogger log = logger ?? NullLogger<GetUserUseCase>.Instance;

    public async Task<Result<User>> GetAsync(
        Guid userId,
        CancellationToken ct)
    {
        try
        {
            var user = await getUser.GetByIdAsync(userId, ct);

            if (user is null)
                return Result.Fail<User>(
                    new NotFoundError("Saved score not found."));

            return Result.Ok(user);
        }
        catch (DomainException ex)
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetUserUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}