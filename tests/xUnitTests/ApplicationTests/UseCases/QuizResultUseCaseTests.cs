using Application.Commands.QuizResultCommands;
using Application.ErrorMessages;
using Application.UseCases.QuizResults;
using Domain.Entities;
using Domain.ValueObjects;
using xUnitTests.ApplicationTests.Fakes;

namespace xUnitTests.ApplicationTests.UseCases
{
    public class QuizResultUseCaseTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;
        private readonly FakeQuizResultRepository repo = new();
        private readonly FakeQuestionRepository questions = new();
        private readonly FakeVersionRepository versions = new();
        private readonly SubmitQuizResultUseCase useCase;
        private readonly SubmitQuizResultCommand command;
        private readonly Question question;
        private readonly Answer correctAnswer;
        private readonly Answer wrongAnswer;

        public QuizResultUseCaseTests()
        {
            var sessions = new FakeSessionRepository();
            var session = Session.Create(sessions.ProjectId, 1, DateTimeOffset.UnixEpoch);
            sessions.Session = session;
            question = TestData.Question(repo.QuizId);
            correctAnswer = question.AddAnswer("8", true, null, 0);
            wrongAnswer = question.AddAnswer("6", false, null, 1);
            questions.Questions.Add(question);
            versions.Versions.Add(TestData.PublishedQuiz(session.ProjectId, repo.QuizId, 1, question));
            useCase = new SubmitQuizResultUseCase(sessions, versions, questions, repo);
            command = new SubmitQuizResultCommand(session.Id, question.Id, correctAnswer.Id);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Submit_records_whether_answer_was_correct(bool isCorrect)
        {
            var submission = isCorrect ? command : command with { AnswerId = wrongAnswer.Id };

            var result = await useCase.SubmitAsync(submission, Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(isCorrect, Assert.Single(repo.Results).IsCorrect);
            Assert.Equal(correctAnswer.Id, result.Value.CorrectAnswerId);
        }

        [Fact]
        public async Task Submit_is_scored_against_the_published_version_not_the_draft()
        {
            // After publishing, staff make the other answer the correct one in the draft.
            question.ReplaceAnswers([
                new AnswerData(correctAnswer.Id, "8", null, false, 0),
                new AnswerData(wrongAnswer.Id, "6", null, true, 1)]);

            var result = await useCase.SubmitAsync(command, Ct);

            Assert.True(result.Value.RecordResult.IsCorrect);
            Assert.Equal(correctAnswer.Id, result.Value.CorrectAnswerId);
        }

        [Fact]
        public async Task Submit_unknown_answer_fails_and_saves_nothing()
        {
            var result = await useCase.SubmitAsync(command with { AnswerId = Guid.NewGuid() }, Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Empty(repo.Results);
        }

        [Fact]
        public async Task Submit_question_that_is_not_in_the_version_fails()
        {
            var result = await useCase.SubmitAsync(command with { QuestionId = Guid.NewGuid() }, Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Empty(repo.Results);
        }

        [Fact]
        public async Task Submit_after_the_question_was_deleted_is_NotFound()
        {
            questions.Questions.Clear();   // the page was deleted after publishing

            var result = await useCase.SubmitAsync(command, Ct);

            Assert.True(result.HasError<NotFoundError>());
            Assert.Empty(repo.Results);
        }

        [Fact]
        public async Task Submit_twice_is_Conflict()
        {
            var first = await useCase.SubmitAsync(command, Ct);
            var second = await useCase.SubmitAsync(command, Ct);

            Assert.True(first.IsSuccess);
            Assert.True(second.HasError<ConflictError>());
            Assert.Single(repo.Results);
        }
    }
}
