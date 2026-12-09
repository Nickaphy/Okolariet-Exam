using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.NicknameUseCases
{
    public interface IGetSuggestionsUseCase
    {
        Task<Result<IReadOnlyList<NicknameWord>>> GetSuggestionsAsync(CancellationToken ct);
    }
}
