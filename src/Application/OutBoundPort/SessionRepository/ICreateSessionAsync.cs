using Domain.Entities;

namespace Application.OutBoundPort.SessionRepository
{
    public interface ICreateSessionAsync
    {
        Task CreateSessionAsync(Session session, CancellationToken ct);
    }
}