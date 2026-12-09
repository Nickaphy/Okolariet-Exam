using Application.Helpers;
using Domain.Entities;

namespace Application.OutBoundPort.NicknameWordRepository
{
    // One page of the word list (admin settings page), sorted alphabetically.
    public interface IListPagedAsync
    {
        Task<PagedList<NicknameWord>> ListPagedAsync(int page, int pageSize, CancellationToken ct);
    }
}
