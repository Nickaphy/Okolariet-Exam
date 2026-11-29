using Application.Helpers;
using FluentResults;

namespace Application.InBoundPort.IStatisticsUseCases
{
    // Inbound ports for the Statistics endpoints. Each method matches one endpoint in openapi.yaml.

    // GET /projects/{projectId}/statistics (kiosk, anonymous)
    public interface IGetProjectStatisticsUseCase { Task<Result<ProjectStatistics>> GetAsync(Guid projectId, CancellationToken ct); }

    // GET /questions/{questionId}/statistics (admin)
    public interface IGetQuestionStatisticsUseCase { Task<Result<QuestionStatistics>> GetAsync(Guid questionId, CancellationToken ct); }

    // DELETE /projects/{projectId}/results (admin)
    public interface IDeleteProjectResultsUseCase { Task<Result> DeleteAsync(Guid projectId, CancellationToken ct); }

    // DELETE /questions/{questionId}/results (admin)
    public interface IDeleteQuestionResultsUseCase { Task<Result> DeleteAsync(Guid questionId, CancellationToken ct); }
}
