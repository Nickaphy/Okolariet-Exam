using System.Diagnostics;
using Application.ErrorMessages;
using Application.InBoundPort.INicknameUseCases;
using Application.OutBoundPort.INicknameWordRepository;
using Domain.Entities;
using FluentResults;

namespace Application.UseCases.Nickname
{
    // GET /nickname-suggestions: 10 random active words the guest builds a nickname from (kiosk, anonymous).
    // A new random set on every call. If fewer than 10 words are active, all of them are returned
    // (DeleteWordUseCase keeps at least 10 active, so that only happens with a nearly empty seed).
    public class GetSuggestionsUseCase(IGetRandomActiveAsync randomActive) : IGetSuggestionsAsync
    {
        public const int SuggestionCount = 10;

        public async Task<Result<IReadOnlyList<NicknameWord>>> GetSuggestionsAsync(CancellationToken ct)
        {
            try
            {
                var words = await randomActive.GetRandomActiveAsync(SuggestionCount, ct);
                return Result.Ok(words);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Infrastructure Failure: {ex.Message}");
                return Result.Fail<IReadOnlyList<NicknameWord>>(new UnexpectedError("An unexpected error occurred while fetching nickname suggestions."));
            }
        }
    }
}
