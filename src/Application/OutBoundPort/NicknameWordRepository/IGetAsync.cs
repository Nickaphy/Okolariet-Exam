using Domain.Entities;

namespace Application.OutBoundPort.NicknameWordRepository
{
    public interface IGetAsync
    {
        Task<NicknameWord?> GetAsync(Guid id, CancellationToken ct);
    }
}
