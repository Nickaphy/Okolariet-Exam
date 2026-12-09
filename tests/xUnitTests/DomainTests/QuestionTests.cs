using Domain.Entities;
using Domain.Exceptions;
using Domain.ValueObjects;

namespace xUnitTests.DomainTests
{
    // Question is the aggregate root, so Answer is tested through it (Answer.Create is internal).
    public class QuestionTests
    {
        [Fact]
        public void Create_sets_properties_and_is_active()
        {
            var moddedTemplateId = Guid.NewGuid();
            var assetId = Guid.NewGuid();

            var question = Question.Create(moddedTemplateId, "Hvad spiser en sæl?", assetId, 3);

            Assert.Equal(moddedTemplateId, question.ModdedTemplateId);
            Assert.Equal("Hvad spiser en sæl?", question.Text);
            Assert.Equal(assetId, question.AssetId);
            Assert.Equal(3, question.SortOrder);
            Assert.True(question.IsActive);
            Assert.Empty(question.Answers);
        }

        [Fact]
        public void Text_of_500_characters_is_allowed()
        {
            var question = Question.Create(Guid.NewGuid(), new string('a', 500), null, 0);

            Assert.Equal(500, question.Text.Length);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_with_blank_text_throws(string text)
        {
            Assert.Throws<ValidationException>(() => Question.Create(Guid.NewGuid(), text, null, 0));
        }

        [Fact]
        public void Create_with_501_characters_throws()
        {
            Assert.Throws<ValidationException>(() => Question.Create(Guid.NewGuid(), new string('a', 501), null, 0));
        }

        [Fact]
        public void Update_changes_text_asset_and_sort_order()
        {
            var question = TestData.Question();
            var assetId = Guid.NewGuid();

            question.Update("Ny tekst", assetId, 7);

            Assert.Equal("Ny tekst", question.Text);
            Assert.Equal(assetId, question.AssetId);
            Assert.Equal(7, question.SortOrder);
        }

        // ---------- ReplaceAnswers ----------

        private static Question QuestionWithTwoAnswers(out Answer a, out Answer b)
        {
            var question = TestData.Question();
            a = question.AddAnswer("A", true, null, 0);
            b = question.AddAnswer("B", false, null, 1);
            return question;
        }

        [Fact]
        public void ReplaceAnswers_updates_known_adds_new_and_deactivates_unlisted()
        {
            var question = QuestionWithTwoAnswers(out var a, out var b);

            question.ReplaceAnswers([
                new AnswerData(a.Id, "A2", null, false, 0),
                new AnswerData(null, "C", null, true, 1)]);

            Assert.Equal("A2", a.Text);
            Assert.False(a.IsCorrect);
            Assert.False(b.IsActive);
            Assert.Equal(3, question.Answers.Count);
            Assert.Equal("C", Assert.Single(question.Answers, x => x.IsActive && x.Id != a.Id).Text);
        }

        [Fact]
        public void ReplaceAnswers_with_invalid_text_changes_nothing()
        {
            var question = QuestionWithTwoAnswers(out var a, out _);

            Assert.Throws<ValidationException>(() => question.ReplaceAnswers([
                new AnswerData(a.Id, "A2", null, true, 0),
                new AnswerData(null, "", null, false, 1)]));

            Assert.Equal("A", a.Text);
            Assert.Equal(2, question.Answers.Count);
        }

        [Fact]
        public void ReplaceAnswers_with_an_id_from_another_question_throws_NotFound()
        {
            var question = QuestionWithTwoAnswers(out _, out _);

            Assert.Throws<NotFoundException>(() => question.ReplaceAnswers([new AnswerData(Guid.NewGuid(), "X", null, true, 0)]));
        }

        [Fact]
        public void ReplaceAnswers_with_the_same_id_twice_throws()
        {
            var question = QuestionWithTwoAnswers(out var a, out _);

            Assert.Throws<ValidationException>(() => question.ReplaceAnswers([
                new AnswerData(a.Id, "A", null, true, 0),
                new AnswerData(a.Id, "A again", null, false, 1)]));
        }

        [Fact]
        public void ReplaceAnswers_ignores_ids_of_deactivated_answers()
        {
            var question = QuestionWithTwoAnswers(out _, out var b);
            b.Deactivate();

            Assert.Throws<NotFoundException>(() => question.ReplaceAnswers([new AnswerData(b.Id, "B", null, false, 0)]));
        }

        [Fact]
        public void Update_with_invalid_text_throws_and_keeps_old_text()
        {
            var question = TestData.Question();
            var oldText = question.Text;

            Assert.Throws<ValidationException>(() => question.Update("", null, 0));
            Assert.Equal(oldText, question.Text);
        }

        [Fact]
        public void Deactivate_is_a_soft_delete()
        {
            var question = TestData.Question();

            question.Deactivate();

            Assert.False(question.IsActive);
        }

        [Fact]
        public void AddAnswer_adds_an_active_answer_linked_to_the_question()
        {
            var question = TestData.Question();

            var answer = question.AddAnswer("8", isCorrect: true, assetId: null, sortOrder: 1);

            Assert.Same(answer, Assert.Single(question.Answers));
            Assert.Equal(question.Id, answer.QuestionId);
            Assert.Equal("8", answer.Text);
            Assert.True(answer.IsCorrect);
            Assert.True(answer.IsActive);
        }

        [Fact]
        public void AddAnswer_with_201_characters_throws()
        {
            var question = TestData.Question();

            Assert.Throws<ValidationException>(() => question.AddAnswer(new string('a', 201), false, null, 0));
            Assert.Empty(question.Answers);
        }

        [Fact]
        public void Answer_Update_changes_values()
        {
            var question = TestData.Question();
            var answer = question.AddAnswer("6", false, null, 0);

            answer.Update("8", true, null, 2);

            Assert.Equal("8", answer.Text);
            Assert.True(answer.IsCorrect);
            Assert.Equal(2, answer.SortOrder);
        }

        [Fact]
        public void Answer_Update_with_blank_text_throws()
        {
            var question = TestData.Question();
            var answer = question.AddAnswer("6", false, null, 0);

            Assert.Throws<ValidationException>(() => answer.Update(" ", false, null, 0));
        }

        [Fact]
        public void HasExactlyOneCorrectAnswer_true_with_one_correct()
        {
            var question = TestData.Question();
            question.AddAnswer("6", false, null, 0);
            question.AddAnswer("8", true, null, 1);

            Assert.True(question.HasExactlyOneCorrectAnswer());
        }

        [Fact]
        public void HasExactlyOneCorrectAnswer_false_with_none_or_two()
        {
            var none = TestData.Question();
            none.AddAnswer("6", false, null, 0);

            var two = TestData.Question();
            two.AddAnswer("6", true, null, 0);
            two.AddAnswer("8", true, null, 1);

            Assert.False(none.HasExactlyOneCorrectAnswer());
            Assert.False(two.HasExactlyOneCorrectAnswer());
        }

        [Fact]
        public void HasExactlyOneCorrectAnswer_ignores_deactivated_answers()
        {
            var question = TestData.Question();
            var oldCorrect = question.AddAnswer("6", true, null, 0);
            question.AddAnswer("8", true, null, 1);

            oldCorrect.Deactivate();

            Assert.True(question.HasExactlyOneCorrectAnswer());
        }
    }
}
