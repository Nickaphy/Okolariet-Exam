using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.IUserUsecases;
using Application.OutBoundPort.IUserRepository;
using Domain.Entities;
using FluentResults;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Users;

public class ListUsersUseCase(
    IListUsersAsync listUsers,
    ILogger<ListUsersUseCase>? logger = null) : IListUsersUseCase
{
    private readonly ILogger log = logger ?? NullLogger<ListUsersUseCase>.Instance;

    public async Task<Result<PagedList<User>>> ListAsync(
        Guid? moddedTemplateId,
        string sort,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        try
        {
            // Re-checked here in case the controller is bypassed.
            if (page < 1 || pageSize < 1 || pageSize > 100)
                return Result.Fail<PagedList<User>>(
                    new BusinessRuleError(
                        "Page must be positive and pageSize must be 1 to 100."));

            if (sort != "bestScore" && sort != "newest")
                return Result.Fail<PagedList<User>>(
                    new BusinessRuleError(
                        "Sort must be bestScore or newest."));

            var entries = await listUsers.ListAsync(
                moddedTemplateId, sort, page, pageSize, ct);

            return Result.Ok(entries);
        }
        catch (DomainException ex)
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListUsersUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}