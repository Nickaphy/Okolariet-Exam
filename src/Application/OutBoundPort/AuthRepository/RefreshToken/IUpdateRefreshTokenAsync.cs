using refreshToken = Domain.Entities.AuthEntities.RefreshToken;

namespace Application.OutBoundPort.AuthRepository.RefreshToken
{
    public interface IUpdateRefreshTokenAsync
    {
        Task UpdateRefreshTokenAsync(refreshToken token, CancellationToken ct = default);
    }
}
