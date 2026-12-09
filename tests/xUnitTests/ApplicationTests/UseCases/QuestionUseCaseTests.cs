using Application.Commands.QuestionCommands;
using Application.ErrorMessages;
using Application.Helpers;
using Application.UseCases.Questions;
using Domain.ValueObjects;
using xUnitTests.ApplicationTests.Fakes;

namespace xUnitTests.ApplicationTests.UseCases
{
    public class QuestionUseCaseTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;

        private readonly FakeQuestionRepository questions = new();
        private readonly FakeAssetRepository assets = new();
        private readonly FakeModdedTemplateRepository moddedTemplates = new();

        // ---------- Create ----------

        [Fact]
        public async Task Create_on_quiz_saves_question()
        {
            var quizId = Guid.NewGuid();
            moddedTemplates.SupportsQuestions.Add(quizId);
            var useCase = new CreateQuestionUseCase(moddedTemplates, assets, questions);

            var result = await useCase.CreateAsync(new CreateQuestionCommand(quizId, "Hvor dybt er havet?", null, 0), Ct);

            Assert.True(result.IsSuccess);
            Assert.Same(result.Value, Assert.Single(questions.Questions));
        }

        [Fact]
        public async Task Create_on_template_without_questions_is_BusinessRuleError()
        {
            var useCase = new CreateQuestionUseCase(moddedTemplates, assets, questions);

            var result = await useCase.CreateAsync(new CreateQuestionCommand(Guid.NewGuid(), "Hej?", null, 0), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Empty(questions.Questions);
        }

        [Fact]
        public async Task Create_with_unknown_asset_is_NotFound()
        {
            var quizId = Guid.NewGuid();
            moddedTemplates.SupportsQuestions.Add(quizId);
            var useCase = new CreateQuestionUseCase(moddedTemplates, assets, questions);

            var result = await useCase.CreateAsync(new CreateQuestionCommand(quizId, "Hej?", Guid.NewGuid(), 0), Ct);

            Assert.True(result.HasError<NotFoundError>());
        }

        [Fact]
        public async Task Create_with_blank_text_is_BusinessRuleError()
        {
            var quizId = Guid.NewGuid();
            moddedTemplates.SupportsQuestions.Add(quizId);
            var useCase = new CreateQuestionUseCase(moddedTemplates, assets, questions);

            var result = await useCase.CreateAsync(new CreateQuestionCommand(quizId, "", null, 0), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Empty(questions.Questions);
        }

        // ---------- Get / List ----------

        [Fact]
        public async Task Get_returns_active_question()
        {
            var question = TestData.Question();
            questions.Questions.Add(question);

            var result = await new GetQuestionUseCase(questions).GetAsync(question.Id, Ct);

            Assert.Same(question, result.Value);
        }

        [Fact]
        public async Task Get_deactivated_question_is_NotFound()
        {
            var question = TestData.Question();
            question.Deactivate();
            questions.Questions.Add(question);

            var result = await new GetQuestionUseCase(questions).GetAsync(question.Id, Ct);

            Assert.True(result.HasError<NotFoundError>());
        }

        [Fact]
        public async Task List_hides_deactivated_questions_and_other_templates()
        {
            var quizId = Guid.NewGuid();
            var active = TestData.Question(quizId);
            var deleted = TestData.Question(quizId);
            deleted.Deactivate();
            questions.Questions.AddRange([active, deleted, TestData.Question()]);

            var result = await new ListQuestionsUseCase(questions).ListAsync(quizId, Ct);

            Assert.Same(active, Assert.Single(result.Value));
        }

        // ---------- Update ----------

        [Fact]
        public async Task Update_changes_and_saves()
        {
            var question = TestData.Question();
            questions.Questions.Add(question);
            var useCase = new UpdateQuestionUseCase(questions, assets, questions);

            var result = await useCase.UpdateAsync(new UpdateQuestionCommand(question.Id, "Ny tekst", null, 4, "*"), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("Ny tekst", question.Text);
            Assert.Equal(1, questions.UpdateCount);
        }

        [Fact]
        public async Task Update_when_saved_by_someone_else_first_is_PreconditionFailed()
        {
            var question = TestData.Question();
            questions.Questions.Add(question);
            questions.ConflictOnSave = true;
            var useCase = new UpdateQuestionUseCase(questions, assets, questions);

            var result = await useCase.UpdateAsync(new UpdateQuestionCommand(question.Id, "Ny tekst", null, 4, "*"), Ct);

            Assert.True(result.HasError<PreconditionFailedError>());
        }

        [Fact]
        public async Task Update_unknown_question_is_NotFound()
        {
            var useCase = new UpdateQuestionUseCase(questions, assets, questions);

            var result = await useCase.UpdateAsync(new UpdateQuestionCommand(Guid.NewGuid(), "Tekst", null, 0, "*"), Ct);

            Assert.True(result.HasError<NotFoundError>());
        }

        [Fact]
        public async Task Update_with_invalid_text_is_BusinessRuleError_and_not_saved()
        {
            var question = TestData.Question();
            questions.Questions.Add(question);
            var useCase = new UpdateQuestionUseCase(questions, assets, questions);

            var result = await useCase.UpdateAsync(new UpdateQuestionCommand(question.Id, new string('a', 501), null, 0, "*"), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Equal(0, questions.UpdateCount);
        }

        // ---------- Answers saved together with the question ----------

        [Fact]
        public async Task Create_with_answers_saves_them_with_the_question()
        {
            var quizId = Guid.NewGuid();
            moddedTemplates.SupportsQuestions.Add(quizId);
            var useCase = new CreateQuestionUseCase(moddedTemplates, assets, questions);

            var result = await useCase.CreateAsync(new CreateQuestionCommand(quizId, "Hvor dybt er havet?", null, 0,
                [new AnswerData(null, "Meget", null, true, 0), new AnswerData(null, "Lidt", null, false, 1)]), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.Value.Answers.Count);
        }

        [Fact]
        public async Task Create_with_an_answer_asset_that_does_not_exist_is_NotFound_and_saves_nothing()
        {
            var quizId = Guid.NewGuid();
            moddedTemplates.SupportsQuestions.Add(quizId);
            var useCase = new CreateQuestionUseCase(moddedTemplates, assets, questions);

            var result = await useCase.CreateAsync(new CreateQuestionCommand(quizId, "Hej?", null, 0,
                [new AnswerData(null, "Meget", Guid.NewGuid(), true, 0)]), Ct);

            Assert.True(result.HasError<NotFoundError>());
            Assert.Empty(questions.Questions);
        }

        [Fact]
        public async Task Update_with_answers_replaces_them_in_one_save()
        {
            var question = TestData.Question();
            var keep = question.AddAnswer("Behold", true, null, 0);
            var drop = question.AddAnswer("Fjern", false, null, 1);
            questions.Questions.Add(question);
            var useCase = new UpdateQuestionUseCase(questions, assets, questions);

            var result = await useCase.UpdateAsync(new UpdateQuestionCommand(question.Id, "Ny tekst", null, 0, "*",
                [new AnswerData(keep.Id, "Ændret", null, true, 0), new AnswerData(null, "Ny", null, false, 1)]), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("Ændret", keep.Text);
            Assert.False(drop.IsActive);
            Assert.Equal(2, question.Answers.Count(a => a.IsActive));
            Assert.Equal(1, questions.UpdateCount);
        }

        [Fact]
        public async Task Update_without_answers_leaves_the_answers_alone()
        {
            var question = TestData.Question();
            var answer = question.AddAnswer("A", true, null, 0);
            questions.Questions.Add(question);
            var useCase = new UpdateQuestionUseCase(questions, assets, questions);

            await useCase.UpdateAsync(new UpdateQuestionCommand(question.Id, "Ny tekst", null, 0, "*"), Ct);

            Assert.True(answer.IsActive);
            Assert.Equal("A", answer.Text);
        }

        [Fact]
        public async Task Update_with_a_stale_ETag_saves_neither_the_question_nor_the_answers()
        {
            var question = TestData.Question();
            var answer = question.AddAnswer("A", true, null, 0);
            questions.Questions.Add(question);
            var oldTag = ETags.For(question);
            answer.Update("Én anden har ændret den", true, null, 0);   // someone else changed only an answer
            var useCase = new UpdateQuestionUseCase(questions, assets, questions);

            var result = await useCase.UpdateAsync(new UpdateQuestionCommand(question.Id, "Min tekst", null, 0, oldTag,
                [new AnswerData(answer.Id, "Mit svar", null, true, 0)]), Ct);

            Assert.True(result.HasError<PreconditionFailedError>());
            Assert.Equal("Én anden har ændret den", answer.Text);
            Assert.Equal(0, questions.UpdateCount);
        }

        [Fact]
        public async Task Update_with_an_answer_id_that_is_not_on_the_question_is_NotFound()
        {
            var question = TestData.Question();
            questions.Questions.Add(question);
            var useCase = new UpdateQuestionUseCase(questions, assets, questions);

            var result = await useCase.UpdateAsync(new UpdateQuestionCommand(question.Id, "Tekst", null, 0, "*",
                [new AnswerData(Guid.NewGuid(), "X", null, true, 0)]), Ct);

            Assert.True(result.HasError<NotFoundError>());
            Assert.Equal(0, questions.UpdateCount);
        }

        [Fact]
        public void The_ETag_changes_when_an_answer_changes_and_not_when_a_deactivated_answer_does()
        {
            var question = TestData.Question();
            var answer = question.AddAnswer("A", true, null, 0);
            var gone = question.AddAnswer("B", false, null, 1);
            gone.Deactivate();
            var before = ETags.For(question);

            gone.Update("B2", false, null, 1);
            Assert.Equal(before, ETags.For(question));

            answer.Update("A2", true, null, 0);
            Assert.NotEqual(before, ETags.For(question));
        }

        // ---------- Delete ----------

        [Fact]
        public async Task Delete_is_a_soft_delete()
        {
            var question = TestData.Question();
            questions.Questions.Add(question);
            var useCase = new DeleteQuestionUseCase(questions, questions);

            var result = await useCase.DeleteAsync(new DeleteQuestionCommand(question.Id), Ct);

            Assert.True(result.IsSuccess);
            Assert.False(question.IsActive);
            Assert.Single(questions.Questions);   // the row is still there
            Assert.Equal(1, questions.UpdateCount);
        }

        [Fact]
        public async Task Delete_twice_is_NotFound_the_second_time()
        {
            var question = TestData.Question();
            questions.Questions.Add(question);
            var useCase = new DeleteQuestionUseCase(questions, questions);

            await useCase.DeleteAsync(new DeleteQuestionCommand(question.Id), Ct);
            var second = await useCase.DeleteAsync(new DeleteQuestionCommand(question.Id), Ct);

            Assert.True(second.HasError<NotFoundError>());
        }
    }
}
