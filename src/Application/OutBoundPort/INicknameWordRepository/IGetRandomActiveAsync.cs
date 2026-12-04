using Domain.Entities;

namespace Application.OutBoundPort.INicknameWordRepository
{
    // Up to "count" random active words (the kiosk's nickname suggestions).
    public interface IGetRandomActiveAsync
    {
        Task<IReadOnlyList<NicknameWord>> GetRandomActiveAsync(int count, CancellationToken ct);
    }
}
