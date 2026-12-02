using Domain.Entities;

namespace Application.OutBoundPort.ISessionRepository
{
    // The outbound port responsible for getting the session including its ProjectId
    public interface IGetSessionByIdAsync
    {
        Task<Session?> GetSessionByIdAsync(
            Guid sessionId,
            CancellationToken ct
        );
    }
}