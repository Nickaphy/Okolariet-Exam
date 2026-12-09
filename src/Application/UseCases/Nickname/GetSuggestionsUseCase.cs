using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Application.ErrorMessages;
using Application.InBoundPort.NicknameUseCases;
using Application.OutBoundPort.NicknameWordRepository;
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;

namespace Application.UseCases.Nickname
{
    // 10 random active words for the kiosk's nickname builder; all of them if fewer than 10 are active.
    public class GetSuggestionsUseCase(IGetRandomActiveAsync randomActive, ILogger<GetSuggestionsUseCase>? logger = null) : IGetSuggestionsUseCase
    {
        private readonly ILogger log = logger ?? NullLogger<GetSuggestionsUseCase>.Instance;

        public const int SuggestionCount = 10;

        public async Task<Result<IReadOnlyList<NicknameWord>>> GetSuggestionsAsync(CancellationToken ct)
        {
            try
            {
                var words = await randomActive.GetRandomActiveAsync(SuggestionCount, ct);
                return Result.Ok(words);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetSuggestionsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
