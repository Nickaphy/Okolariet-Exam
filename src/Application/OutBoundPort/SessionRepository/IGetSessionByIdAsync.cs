using Domain.Entities;

namespace Application.OutBoundPort.SessionRepository
{
    public interface IGetSessionByIdAsync
    {
        Task<Session?> GetSessionByIdAsync(
            Guid sessionId,
            CancellationToken ct
        );
    }
}