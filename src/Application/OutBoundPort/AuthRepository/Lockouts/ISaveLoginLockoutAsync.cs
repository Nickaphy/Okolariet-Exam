using Domain.Entities.AuthEntities;

namespace Application.OutBoundPort.AuthRepository.Lockouts
{
    public interface ISaveLoginLockoutAsync
    {
        Task SaveLoginLockoutAsync(LoginLockout lockout, CancellationToken ct = default);
    }
}
