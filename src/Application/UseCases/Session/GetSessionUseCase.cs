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
    // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
    // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
    private readonly ILogger log = logger ?? NullLogger<GetSessionUseCase>.Instance;

    public async Task<Result<SessionSummary>> GetAsync(
        Guid sessionId,
        CancellationToken ct)
    {
        try
        {
            // Ask the read adapter for this session's progress and comparison.
            var summary = await getSummary.GetSummaryAsync(sessionId, ct);

            // The controller maps this failure to HTTP 404.
            if (summary is null)
                return Result.Fail<SessionSummary>(
                    new NotFoundError("Session not found."));

            // Return the summary for the controller's HTTP 200 response.
            return Result.Ok(summary);
        }
        catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
        {
            return Result.Fail(DomainErrors.From(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
        {
            log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetSessionUseCase));
            return Result.Fail(new UnexpectedError("An unexpected error occurred."));
        }
    }
}