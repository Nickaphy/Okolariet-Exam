using refreshToken = Domain.Entities.AuthEntities.RefreshToken;

namespace Application.OutBoundPort.AuthRepository.RefreshToken
{
    public interface IAddRefreshTokenAsync
    {
        Task AddRefreshTokenAsync(refreshToken token, CancellationToken ct = default);
    }
}
