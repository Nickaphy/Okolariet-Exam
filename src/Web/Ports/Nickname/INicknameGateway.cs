using Refit;
using Web.Api.Contracts;
using Web.Ports.Helpers;

namespace Web.Ports.Nickname
{
    // Mirrors the generated Refit client's methods, but must not use Refit or HTTP types.
    public interface INicknameGateway
    {
        Task<IReadOnlyList<NicknameWord>> GetSuggestionsAsync(CancellationToken ct = default);
        Task<PagedResult<NicknameWord>> ListWordsAsync(int page = 1, int pageSize = 20, CancellationToken ct = default);
        Task<NicknameWord> CreateNicknameWord(NicknameWordInput body, CancellationToken cancellationToken = default);
        Task DeleteNicknameWord(Guid nicknameWordId, CancellationToken cancellationToken = default);
    }
}
