using Domain.Entities;

namespace Application.OutBoundPort.NicknameWordRepository
{
    public interface IRemoveAsync
    {
        Task RemoveAsync(NicknameWord word, CancellationToken ct);
    }
}
