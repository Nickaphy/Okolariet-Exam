using Application.Helpers;

namespace Application.OutBoundPort.IStatisticsRepository
{
    // Outbound ports for statistics. One interface per action, as in the other repositories.
    // Existence checks reuse IProjectExistsAsync and IGetQuestionByIdAsync.

    // Counts for one project (sessions, answers, correct answers).
    public interface IGetProjectResultCountsAsync { Task<ProjectResultCounts> GetProjectResultCountsAsync(Guid projectId, CancellationToken ct); }

    // Counts per answer option for one question.
    public interface IGetQuestionResultCountsAsync { Task<QuestionResultCounts> GetQuestionResultCountsAsync(Guid questionId, CancellationToken ct); }

    // Deletes all sessions of a project. The database cascades this to their quiz results and saved users.
    public interface IDeleteProjectResultsAsync { Task DeleteProjectResultsAsync(Guid projectId, CancellationToken ct); }

    // Deletes all quiz results for one question (sessions and users are kept).
    public interface IDeleteQuestionResultsAsync { Task DeleteQuestionResultsAsync(Guid questionId, CancellationToken ct); }
}
