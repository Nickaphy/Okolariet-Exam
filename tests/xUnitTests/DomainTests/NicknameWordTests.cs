using Domain.Entities;

namespace xUnitTests.DomainTests
{
    public class NicknameWordTests
    {
        // Keep the word text and activate it by default so a new entry can be used in suggestions.
        [Fact]
        public void Create_sets_text_and_is_active_by_default()
        {
            var word = NicknameWord.Create("Modig");

            Assert.Equal("Modig", word.Text);
            Assert.True(word.IsActive);
            Assert.NotEqual(Guid.Empty, word.Id);
        }

        // Allow an inactive word so staff can retain an entry without offering it to visitors.
        [Fact]
        public void Create_can_make_an_inactive_word()
        {
            var word = NicknameWord.Create("Modig", isActive: false);

            Assert.False(word.IsActive);
        }

        // Give two words different IDs so each entry can be selected and managed separately.
        [Fact]
        public void Two_words_get_different_ids()
        {
            var first = NicknameWord.Create("Modig");
            var second = NicknameWord.Create("Modig");

            Assert.NotEqual(first.Id, second.Id);
        }

        // Reject a missing word so the dictionary does not contain blank suggestions.
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Create_without_text_throws(string? text)
        {
            Assert.Throws<ArgumentException>(() => NicknameWord.Create(text!));
        }
    }
}
