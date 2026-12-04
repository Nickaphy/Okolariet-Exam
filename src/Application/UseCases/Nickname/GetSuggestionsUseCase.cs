using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Application.ErrorMessages;
using Application.InBoundPort.INicknameUseCases;
using Application.OutBoundPort.INicknameWordRepository;
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;

namespace Application.UseCases.Nickname
{
    // GET /nickname-suggestions: 10 random active words the guest builds a nickname from (kiosk, anonymous).
    // A new random set on every call. If fewer than 10 words are active, all of them are returned
    // (DeleteWordUseCase keeps at least 10 active, so that only happens with a nearly empty seed).
    public class GetSuggestionsUseCase(IGetRandomActiveAsync randomActive, ILogger<GetSuggestionsUseCase>? logger = null) : IGetSuggestionsAsync
    {
        // Unexpected errors (e.g. the database is down) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out; in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<GetSuggestionsUseCase>.Instance;

        public const int SuggestionCount = 10;

        public async Task<Result<IReadOnlyList<NicknameWord>>> GetSuggestionsAsync(CancellationToken ct)
        {
            try
            {
                var words = await randomActive.GetRandomActiveAsync(SuggestionCount, ct);
                return Result.Ok(words);
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetSuggestionsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
