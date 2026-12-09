using Application.ErrorMessages;                         // NotFoundError
using Application.Helpers;                               // ProjectResultCounts, QuestionResultCounts, AnswerCount
using Application.OutBoundPort.IProjectRepository;       // IProjectExistsAsync
using Application.OutBoundPort.IQuestionRepository;      // IGetQuestionByIdAsync
using Application.OutBoundPort.IStatisticsRepository;    // count/delete ports
using Application.UseCases.Statistics;                   // the four use cases
using Domain.Entities;                                   // Question
using Moq;

namespace MoqTests.UseCases.Statistics
{
    public class StatisticsMoqTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;

        private readonly Mock<IProjectExistsAsync> projectExists = new();
        private readonly Mock<IGetQuestionByIdAsync> getQuestion = new();
        private readonly Mock<IGetProjectResultCountsAsync> projectCounts = new();
        private readonly Mock<IGetQuestionResultCountsAsync> questionCounts = new();
        private readonly Mock<IDeleteProjectResultsAsync> deleteProject = new();
        private readonly Mock<IDeleteQuestionResultsAsync> deleteQuestion = new();

        // Calculate two correct answers out of three answers, rather than four sessions, so the
        // percentage uses the right denominator.
        [Fact]
        public async Task Project_statistics_average_is_correct_answers_over_all_answers()
        {
            var id = Guid.NewGuid();
            projectExists.Setup(e => e.ProjectExistsAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            projectCounts.Setup(c => c.GetProjectResultCountsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ProjectResultCounts(TotalSessions: 4, TotalAnswers: 3, CorrectAnswers: 2));

            var result = await new GetProjectStatisticsUseCase(projectExists.Object, projectCounts.Object).GetAsync(id, Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(4, result.Value.TotalSessions);
            Assert.Equal(66.7, result.Value.AverageCorrectPercentage);
        }

        // Return zero when there are no answers so statistics avoid division by zero.
        [Fact]
        public async Task Project_without_answers_has_zero_percent()
        {
            var id = Guid.NewGuid();
            projectExists.Setup(e => e.ProjectExistsAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            projectCounts.Setup(c => c.GetProjectResultCountsAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ProjectResultCounts(0, 0, 0));

            var result = await new GetProjectStatisticsUseCase(projectExists.Object, projectCounts.Object).GetAsync(id, Ct);

            Assert.Equal(0.0, result.Value.AverageCorrectPercentage);
        }

        // Return NotFound for a missing project so it is distinguishable from a project with no
        // results.
        [Fact]
        public async Task Unknown_project_is_NotFound()
        {
            var result = await new GetProjectStatisticsUseCase(projectExists.Object, projectCounts.Object).GetAsync(Guid.NewGuid(), Ct);

            Assert.True(result.HasError<NotFoundError>());
        }

        // Calculate each answer's share separately so staff can see how visitors' choices were
        // distributed.
        [Fact]
        public async Task Question_statistics_give_a_percentage_per_answer()
        {
            var question = Question.Create(Guid.NewGuid(), "Hvor mange ben har en edderkop?", null, 1);
            var a = Guid.NewGuid(); var b = Guid.NewGuid();
            getQuestion.Setup(g => g.GetQuestionByIdAsync(question.Id, It.IsAny<CancellationToken>())).ReturnsAsync(question);
            questionCounts.Setup(c => c.GetQuestionResultCountsAsync(question.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new QuestionResultCounts([new AnswerCount(a, 3), new AnswerCount(b, 1)], CorrectAnswers: 3));

            var result = await new GetQuestionStatisticsUseCase(getQuestion.Object, questionCounts.Object).GetAsync(question.Id, Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(4, result.Value.TotalAnswers);
            Assert.Equal(75.0, result.Value.CorrectPercentage);
            Assert.Equal(new[] { 75.0, 25.0 }, result.Value.Answers.Select(x => x.Percentage));
        }

        // Skip result deletion for a missing project so no unrelated data is affected.
        [Fact]
        public async Task Deleting_results_of_an_unknown_project_is_NotFound_and_deletes_nothing()
        {
            var result = await new DeleteProjectResultsUseCase(projectExists.Object, deleteProject.Object).DeleteAsync(Guid.NewGuid(), Ct);

            Assert.True(result.HasError<NotFoundError>());
            deleteProject.Verify(d => d.DeleteProjectResultsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        // Skip result deletion for a missing question so no other question loses its results.
        [Fact]
        public async Task Deleting_results_of_an_unknown_question_is_NotFound_and_deletes_nothing()
        {
            var result = await new DeleteQuestionResultsUseCase(getQuestion.Object, deleteQuestion.Object).DeleteAsync(Guid.NewGuid(), Ct);

            Assert.True(result.HasError<NotFoundError>());
            deleteQuestion.Verify(d => d.DeleteQuestionResultsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
