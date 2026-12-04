using Application.Models;
using FluentResults;

namespace Application.InBoundPort.ISessionUseCase
{
    public interface IGetSessionUseCase
    {
        Task<Result<SessionSummary>> GetAsync(
            Guid sessionId,
            CancellationToken ct);
    }
}