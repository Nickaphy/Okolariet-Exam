using Application.ErrorMessages;                         // BusinessRuleError, UnexpectedError
using Application.Helpers;                               // PagedList
using Application.OutBoundPort.INicknameWordRepository;  // IGetRandomActiveAsync, IListPagedAsync
using Application.UseCases.Nickname;                     // GetSuggestionsUseCase, ListWordsUseCase
using Domain.Entities;                                   // NicknameWord
using Moq;

namespace MoqTests.UseCases.Nickname
{
    public class SuggestionsAndListMoqTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;

        private readonly Mock<IGetRandomActiveAsync> randomActive = new();
        private readonly Mock<IListPagedAsync> listPaged = new();

        // Request ten random active words so visitors get varied, usable nickname options.
        [Fact]
        public async Task Suggestions_ask_for_ten_random_active_words()
        {
            var words = Enumerable.Range(1, 10).Select(i => NicknameWord.Create($"Ord{i}")).ToList();
            randomActive.Setup(r => r.GetRandomActiveAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(words);

            var result = await new GetSuggestionsUseCase(randomActive.Object).GetSuggestionsAsync(Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value.Count);
        }

        // Report a repository failure as an unexpected error so it cannot be mistaken for an empty
        // suggestion list.
        [Fact]
        public async Task Suggestions_database_failure_is_UnexpectedError()
        {
            randomActive.Setup(r => r.GetRandomActiveAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("db down"));

            var result = await new GetSuggestionsUseCase(randomActive.Object).GetSuggestionsAsync(Ct);

            Assert.True(result.HasError<UnexpectedError>());
        }

        // Return the requested word page so the client can display the right slice of the
        // dictionary.
        [Fact]
        public async Task List_returns_the_requested_page()
        {
            var page = new PagedList<NicknameWord>([NicknameWord.Create("Ræv")], 2, 1, 5);
            listPaged.Setup(l => l.ListPagedAsync(2, 1, It.IsAny<CancellationToken>())).ReturnsAsync(page);

            var result = await new ListWordsUseCase(listPaged.Object).ListWordsAsync(2, 1, Ct);

            Assert.True(result.IsSuccess);
            Assert.Same(page, result.Value);
        }

        // Reject bad paging values so the repository is not asked for an invalid page.
        [Theory]
        [InlineData(0, 20)]
        [InlineData(1, 0)]
        [InlineData(1, 101)]
        public async Task List_with_invalid_paging_is_BusinessRuleError(int page, int pageSize)
        {
            var result = await new ListWordsUseCase(listPaged.Object).ListWordsAsync(page, pageSize, Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            listPaged.Verify(l => l.ListPagedAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
