using Application.Models;
using FluentResults;

namespace Application.InBoundPort.SessionUseCases
{
    public interface IGetSessionUseCase
    {
        Task<Result<SessionSummary>> GetAsync(
            Guid sessionId,
            CancellationToken ct);
    }
}