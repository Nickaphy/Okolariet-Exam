using Domain.Entities;

namespace Application.OutBoundPort.INicknameWordRepository
{
    // Up to "count" randomly chosen active words (the kiosk's nickname suggestions).
    public interface IGetRandomActiveAsync
    {
        Task<IReadOnlyList<NicknameWord>> GetRandomActiveAsync(int count, CancellationToken ct);
    }
}
