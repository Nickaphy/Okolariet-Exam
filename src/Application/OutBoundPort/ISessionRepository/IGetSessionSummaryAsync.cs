using Application.Models;

namespace Application.OutBoundPort.ISessionRepository
{
    public interface IGetSessionSummaryAsync
    {
        // Returns null when the session does not exist.
        Task<SessionSummary?> GetSummaryAsync(
            Guid sessionId,
            CancellationToken ct);
    }
}