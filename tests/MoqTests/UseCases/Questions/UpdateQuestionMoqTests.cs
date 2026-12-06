using Application.Commands.QuestionCommands;           // UpdateQuestionCommand
using Application.ErrorMessages;                       // NotFoundError, BusinessRuleError, Precondition*Error
using Application.Helpers;                             // ETags
using Application.OutBoundPort.IAssetRepository;       // IAssetExistsAsync
using Application.OutBoundPort.IQuestionRepository;    // IGetQuestionByIdAsync, IUpdateQuestionAsync
using Application.UseCases.Questions;                  // UpdateQuestionUseCase
using Domain.Entities;                                 // Question
using Moq;

namespace MoqTests.UseCases.Questions
{
    public class UpdateQuestionMoqTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;

        private readonly Mock<IGetQuestionByIdAsync> getQuestion = new();
        private readonly Mock<IAssetExistsAsync> assetExists = new();
        private readonly Mock<IUpdateQuestionAsync> update = new();

        private readonly Question question = Question.Create(Guid.NewGuid(), "Gammel tekst", null, 1);

        public UpdateQuestionMoqTests()
        {
            getQuestion.Setup(g => g.GetQuestionByIdAsync(question.Id, It.IsAny<CancellationToken>())).ReturnsAsync(question);
        }

        private UpdateQuestionUseCase CreateUseCase() => new(getQuestion.Object, assetExists.Object, update.Object);

        // ifMatch "*" = "whatever version is there", so the ETag check passes (it has tests of its own below).
        private static UpdateQuestionCommand Command(Guid id, string text = "Ny tekst", Guid? assetId = null, int sortOrder = 2,
            string? ifMatch = "*")
            => new(id, text, assetId, sortOrder, ifMatch);

        private void AssertUnchanged()
        {
            Assert.Equal("Gammel tekst", question.Text);
            Assert.Null(question.AssetId);
            Assert.Equal(1, question.SortOrder);
            update.Verify(u => u.UpdateQuestionAsync(It.IsAny<Question>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Update_changes_text_asset_and_sort_order()
        {
            var assetId = Guid.NewGuid();
            assetExists.Setup(a => a.AssetExistsAsync(assetId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var result = await CreateUseCase().UpdateAsync(Command(question.Id, "Ny tekst", assetId, 2), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("Ny tekst", question.Text);
            Assert.Equal(assetId, question.AssetId);
            Assert.Equal(2, question.SortOrder);
            update.Verify(u => u.UpdateQuestionAsync(question, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Deleted_question_is_NotFound()
        {
            question.Deactivate();

            var result = await CreateUseCase().UpdateAsync(Command(question.Id), Ct);

            Assert.True(result.HasError<NotFoundError>());
            AssertUnchanged();
        }

        [Fact]
        public async Task Unknown_question_is_NotFound()
        {
            var result = await CreateUseCase().UpdateAsync(Command(Guid.NewGuid()), Ct);

            Assert.True(result.HasError<NotFoundError>());
            update.Verify(u => u.UpdateQuestionAsync(It.IsAny<Question>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Unknown_asset_is_NotFound_and_the_question_is_unchanged()
        {
            var result = await CreateUseCase().UpdateAsync(Command(question.Id, assetId: Guid.NewGuid()), Ct);

            Assert.True(result.HasError<NotFoundError>());
            AssertUnchanged();
        }

        [Fact]
        public async Task Empty_text_is_BusinessRuleError_and_the_question_is_unchanged()
        {
            var result = await CreateUseCase().UpdateAsync(Command(question.Id, text: ""), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            AssertUnchanged();
        }

        [Fact]
        public async Task Missing_IfMatch_is_PreconditionRequired_and_the_question_is_unchanged()
        {
            var result = await CreateUseCase().UpdateAsync(Command(question.Id, ifMatch: null), Ct);

            Assert.True(result.HasError<PreconditionRequiredError>());
            AssertUnchanged();
        }

        [Fact]
        public async Task Stale_IfMatch_is_PreconditionFailed_and_the_question_is_unchanged()
        {
            var result = await CreateUseCase().UpdateAsync(Command(question.Id, ifMatch: "\"forældet\""), Ct);

            Assert.True(result.HasError<PreconditionFailedError>());
            AssertUnchanged();
        }

        [Fact]
        public async Task Current_ETag_is_accepted()
        {
            var result = await CreateUseCase().UpdateAsync(Command(question.Id, ifMatch: ETags.For(question)), Ct);

            Assert.True(result.IsSuccess);
        }
    }
}
