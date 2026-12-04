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
    // GET /nickname-words: one page of the approved word list (admin settings page).
    // The controller already validates page >= 1 and pageSize 1-100 ([Range]); checked again here
    // so the use case is safe on its own (fx in tests).
    public class ListWordsUseCase(IListPagedAsync listPaged, ILogger<ListWordsUseCase>? logger = null) : IListWordsAsync
    {
        // Unexpected errors (e.g. the database is down) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out; in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<ListWordsUseCase>.Instance;

        public async Task<Result<PagedList<NicknameWord>>> ListWordsAsync(int page, int pageSize, CancellationToken ct)
        {
            try
            {
                if (page < 1 || pageSize is < 1 or > 100)
                    return Result.Fail<PagedList<NicknameWord>>(new BusinessRuleError("page must be at least 1 and pageSize between 1 and 100."));

                return Result.Ok(await listPaged.ListPagedAsync(page, pageSize, ct));
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListWordsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
