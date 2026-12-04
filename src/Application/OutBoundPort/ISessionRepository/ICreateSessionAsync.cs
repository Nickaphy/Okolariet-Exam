using Domain.Entities;

namespace Application.OutBoundPort.ISessionRepository
{
    public interface ICreateSessionAsync
    {
        Task CreateSessionAsync(Session session, CancellationToken ct);
    }
}