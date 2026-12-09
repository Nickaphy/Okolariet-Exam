using refreshToken = Domain.Entities.AuthEntities.RefreshToken;

namespace Application.OutBoundPort.AuthRepository.RefreshToken
{
    public interface IGetRefreshTokenByHashAsync
    {
        Task<refreshToken?> GetRefreshTokenByHashAsync(string tokenHash, CancellationToken ct = default);
    }
}
