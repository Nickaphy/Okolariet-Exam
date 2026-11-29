using System.Diagnostics;
using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.INicknameUseCases;
using Application.OutBoundPort.INicknameWordRepository;
using Domain.Entities;
using FluentResults;

namespace Application.UseCases.Nickname
{
    // GET /nickname-words: one page of the approved word list (admin settings page).
    // The controller already validates page >= 1 and pageSize 1-100 ([Range]); checked again here
    // so the use case is safe on its own (fx in tests).
    public class ListWordsUseCase(IListPagedAsync listPaged) : IListWordsAsync
    {
        public async Task<Result<PagedList<NicknameWord>>> ListWordsAsync(int page, int pageSize, CancellationToken ct)
        {
            if (page < 1 || pageSize is < 1 or > 100)
                return Result.Fail<PagedList<NicknameWord>>(new BusinessRuleError("page must be at least 1 and pageSize between 1 and 100."));

            try
            {
                return Result.Ok(await listPaged.ListPagedAsync(page, pageSize, ct));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Infrastructure Failure: {ex.Message}");
                return Result.Fail<PagedList<NicknameWord>>(new UnexpectedError("An unexpected error occurred while listing nickname words."));
            }
        }
    }
}
