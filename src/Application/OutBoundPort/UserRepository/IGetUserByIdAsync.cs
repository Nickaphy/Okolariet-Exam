using Domain.Entities;

namespace Application.OutBoundPort.UserRepository
{
    public interface IGetUserByIdAsync
    {
        Task<User?> GetByIdAsync(Guid userId, CancellationToken ct);
    }
}