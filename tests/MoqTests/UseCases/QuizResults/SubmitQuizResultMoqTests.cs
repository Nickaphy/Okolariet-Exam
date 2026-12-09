using Application.Commands.QuizResultCommands;
using Application.ErrorMessages;
using Application.Models;
using Application.OutBoundPort.QuestionRepository;
using Application.OutBoundPort.QuizResultRepository;
using Application.OutBoundPort.SessionRepository;
using Application.OutBoundPort.VersionRepository;
using Application.UseCases.QuizResults;
using Domain.Entities;
using Domain.ValueObjects;
using FluentResults;
using Moq;
using MoqTests.TestHelpers;

namespace MoqTests.UseCases.QuizResults
{
    // Spec (contracts/openapi.yaml, POST /results): the server checks correctness against the published version the
    // session plays. The question and the answer must be part of that version (otherwise 422); a question deleted after
    // publishing is 404. A question can be answered once per session (otherwise 409).
    public class SubmitQuizResultMoqTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;

        private readonly Mock<IGetSessionByIdAsync> getSession = new();
        private readonly Mock<IGetVersionAsync> getVersion = new();
        private readonly Mock<IGetQuestionByIdAsync> getQuestion = new();
        private readonly Mock<ITryAddQuizResultAsync> addResult = new();

        private readonly Guid projectId = Guid.NewGuid();
        private readonly Session session;
        private readonly Question question;
        private readonly Answer correct;
        private readonly Answer wrong;

        public SubmitQuizResultMoqTests()
        {
            session = Session.Create(projectId, 1, MockTime.Now);
            question = Question.Create(Guid.NewGuid(), "Hvad spiser en sæl?", null, 1);
            correct = question.AddAnswer("Fisk", true, null, 1);
            wrong = question.AddAnswer("Græs", false, null, 2);

            getSession.Setup(g => g.GetSessionByIdAsync(session.Id, It.IsAny<CancellationToken>())).ReturnsAsync(session);
            getVersion.Setup(g => g.GetVersionAsync(projectId, 1, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(PublishedQuiz.Of(projectId, question.ModdedTemplateId, 1, question));
            getQuestion.Setup(g => g.GetQuestionByIdAsync(question.Id, It.IsAny<CancellationToken>())).ReturnsAsync(question);
            addResult.Setup(a => a.TryAddAsync(It.IsAny<QuizResult>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        }

        private SubmitQuizResultUseCase CreateUseCase() => new(getSession.Object, getVersion.Object, getQuestion.Object, addResult.Object);

        private Task<Result<SubmittedQuizAnswer>> Submit(Guid answerId, Guid? questionId = null)
            => CreateUseCase().SubmitAsync(new SubmitQuizResultCommand(session.Id, questionId ?? question.Id, answerId), Ct);

        private void AssertNothingSaved()
            => addResult.Verify(a => a.TryAddAsync(It.IsAny<QuizResult>(), It.IsAny<CancellationToken>()), Times.Never);

        // ---------- Success ----------

        [Fact]
        public async Task Correct_answer_is_saved_as_correct()
        {
            var result = await Submit(correct.Id);

            Assert.True(result.IsSuccess);
            Assert.True(result.Value.RecordResult.IsCorrect);
            Assert.Equal(correct.Id, result.Value.CorrectAnswerId);
            addResult.Verify(a => a.TryAddAsync(
                It.Is<QuizResult>(r => r.SessionId == session.Id && r.QuestionId == question.Id && r.AnswerId == correct.Id),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Wrong_answer_is_saved_as_wrong_and_the_correct_answer_is_returned()
        {
            var result = await Submit(wrong.Id);

            Assert.True(result.IsSuccess);
            Assert.False(result.Value.RecordResult.IsCorrect);
            Assert.Equal(correct.Id, result.Value.CorrectAnswerId);
        }

        [Fact]
        public async Task Changes_to_the_draft_after_publishing_do_not_change_the_score()
        {
            // Staff swap the correct answer and remove the old one in the draft; the guest still plays version 1.
            question.ReplaceAnswers([new AnswerData(wrong.Id, "Græs", null, true, 2)]);

            var result = await Submit(correct.Id);

            Assert.True(result.IsSuccess);
            Assert.True(result.Value.RecordResult.IsCorrect);
        }

        [Fact]
        public async Task Answering_the_same_question_twice_is_Conflict()
        {
            addResult.Setup(a => a.TryAddAsync(It.IsAny<QuizResult>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var result = await Submit(correct.Id);

            Assert.True(result.HasError<ConflictError>());
        }

        // ---------- 404 ----------

        [Fact]
        public async Task Unknown_session_is_NotFound()
        {
            var result = await CreateUseCase().SubmitAsync(new SubmitQuizResultCommand(Guid.NewGuid(), question.Id, correct.Id), Ct);

            Assert.True(result.HasError<NotFoundError>());
            AssertNothingSaved();
        }

        [Fact]
        public async Task Question_deleted_after_publishing_is_NotFound()
        {
            getQuestion.Setup(g => g.GetQuestionByIdAsync(question.Id, It.IsAny<CancellationToken>())).ReturnsAsync((Question?)null);

            var result = await Submit(correct.Id);

            Assert.True(result.HasError<NotFoundError>());
            AssertNothingSaved();
        }

        // ---------- 422 ----------

        [Fact]
        public async Task Question_that_is_not_in_the_version_is_BusinessRuleError()
        {
            var result = await Submit(correct.Id, questionId: Guid.NewGuid());

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }

        [Fact]
        public async Task Answer_from_another_question_is_BusinessRuleError()
        {
            var result = await Submit(Guid.NewGuid());

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }

        [Fact]
        public async Task Answer_added_after_publishing_is_BusinessRuleError()
        {
            var added = question.AddAnswer("Krebs", false, null, 3);   // only in the draft

            var result = await Submit(added.Id);

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }

        [Fact]
        public async Task Missing_version_is_BusinessRuleError()
        {
            getVersion.Setup(g => g.GetVersionAsync(projectId, 1, It.IsAny<CancellationToken>())).ReturnsAsync((PublishedVersion?)null);

            var result = await Submit(correct.Id);

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }
    }
}
