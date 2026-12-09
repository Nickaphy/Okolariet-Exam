using Application.Helpers;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.NicknameUseCases
{
    public interface IListWordsUseCase
    {
        Task<Result<PagedList<NicknameWord>>> ListWordsAsync(int page, int pageSize, CancellationToken ct);
    }
}
