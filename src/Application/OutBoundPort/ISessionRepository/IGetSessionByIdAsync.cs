using Domain.Entities;

namespace Application.OutBoundPort.ISessionRepository
{
    public interface IGetSessionByIdAsync
    {
        Task<Session?> GetSessionByIdAsync(
            Guid sessionId,
            CancellationToken ct
        );
    }
}