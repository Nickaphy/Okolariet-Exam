using Application.ErrorMessages;
using Application.InBoundPort.ISessionUseCase;
using Application.Models;
using Application.OutBoundPort.ISessionRepository;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Sessions;

public class GetSessionUseCase(
    IGetSessionSummaryAsync getSummary,
    ILogger<GetSessionUseCase>? logger = null) : IGetSessionUseCase
{
    private readonly ILogger log = logger ?? NullLogger<GetSessionUseCase>.Instance;

    public async Task<Result<SessionSummary>> GetAsync(
        Guid sessionId,
        CancellationToken ct)
    {
        try
        {
            var summary = await getSummary.GetSummaryAsync(sessionId, ct);

            if (summary is null)
                return Result.Fail<SessionSummary>(
                    new NotFoundError("Session not found."));

            return Result.Ok(summary);
        }
        catch (DomainException ex)
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetSessionUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}