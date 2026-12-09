using Domain.Entities;

namespace Application.OutBoundPort.NicknameWordRepository
{
    // Up to "count" random active words (the kiosk's nickname suggestions).
    public interface IGetRandomActiveAsync
    {
        Task<IReadOnlyList<NicknameWord>> GetRandomActiveAsync(int count, CancellationToken ct);
    }
}
