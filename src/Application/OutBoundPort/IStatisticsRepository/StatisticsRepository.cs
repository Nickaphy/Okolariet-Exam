using Application.Helpers;

namespace Application.OutBoundPort.IStatisticsRepository
{
    // Outbound ports for statistics, one interface per action.
    // Existence checks reuse IProjectExistsAsync and IGetQuestionByIdAsync.

    public interface IGetProjectResultCountsAsync { Task<ProjectResultCounts> GetProjectResultCountsAsync(Guid projectId, CancellationToken ct); }

    public interface IGetQuestionResultCountsAsync { Task<QuestionResultCounts> GetQuestionResultCountsAsync(Guid questionId, CancellationToken ct); }

    // Deletes all sessions of a project. The database cascades this to their quiz results and saved users.
    public interface IDeleteProjectResultsAsync { Task DeleteProjectResultsAsync(Guid projectId, CancellationToken ct); }

    // Deletes all quiz results for one question (sessions and users are kept).
    public interface IDeleteQuestionResultsAsync { Task DeleteQuestionResultsAsync(Guid questionId, CancellationToken ct); }
}
