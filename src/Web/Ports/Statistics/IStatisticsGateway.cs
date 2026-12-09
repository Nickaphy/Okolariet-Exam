using Web.Api.Contracts;

namespace Web.Ports.Statistics
{
    // Totals per exhibition and per question, and resetting them (admin).
    public interface IStatisticsGateway
    {
        Task<ProjectStatistics> GetProjectStatistics(Guid projectId, CancellationToken ct = default);
        Task<QuestionStatistics> GetQuestionStatistics(Guid questionId, CancellationToken ct = default);
        Task DeleteProjectResults(Guid projectId, CancellationToken ct = default);
        Task DeleteQuestionResults(Guid questionId, CancellationToken ct = default);
    }
}
