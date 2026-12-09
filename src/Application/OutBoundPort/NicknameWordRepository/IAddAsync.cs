using Domain.Entities;

namespace Application.OutBoundPort.NicknameWordRepository
{
    public interface IAddAsync
    {
        Task AddAsync(NicknameWord word, CancellationToken ct);
    }
}
