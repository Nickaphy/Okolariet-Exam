using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.INicknameUseCases;
using Application.OutBoundPort.INicknameWordRepository;
using Domain.Entities;
using FluentResults;
using Domain.Exceptions;

namespace Application.UseCases.Nickname
{
    // One page of the approved word list. Page limits are re-checked so the use case is safe on its own.
    public class ListWordsUseCase(IListPagedAsync listPaged, ILogger<ListWordsUseCase>? logger = null) : IListWordsAsync
    {
        private readonly ILogger log = logger ?? NullLogger<ListWordsUseCase>.Instance;

        public async Task<Result<PagedList<NicknameWord>>> ListWordsAsync(int page, int pageSize, CancellationToken ct)
        {
            try
            {
                if (page < 1 || pageSize is < 1 or > 100)
                    return Result.Fail<PagedList<NicknameWord>>(new BusinessRuleError("page must be at least 1 and pageSize between 1 and 100."));

                return Result.Ok(await listPaged.ListPagedAsync(page, pageSize, ct));
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListWordsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
