using Domain.Entities;

namespace Application.OutBoundPort.IUserRepository
{
    public interface IGetUserByIdAsync
    {
        Task<User?> GetByIdAsync(Guid userId, CancellationToken ct);
    }
}