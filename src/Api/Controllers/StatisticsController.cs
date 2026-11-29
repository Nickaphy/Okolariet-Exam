using Api.Helpers;
using Api.Responses.StatisticsResponses;
using Application.InBoundPort.IStatisticsUseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// Statistics (tag "Statistics" in openapi.yaml). The routes hang under projects and questions,
// so each action has its full route. Admin only (fallback policy), except the project statistics,
// which the kiosk shows to guests.
[ApiController]
public class StatisticsController(
    IGetProjectStatisticsUseCase projectStatistics,
    IGetQuestionStatisticsUseCase questionStatistics,
    IDeleteProjectResultsUseCase deleteProjectResults,
    IDeleteQuestionResultsUseCase deleteQuestionResults) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("api/v1/projects/{projectId:guid}/statistics")]
    public async Task<ActionResult<ProjectStatisticsResponse>> GetProjectStatistics(Guid projectId, CancellationToken ct)
    {
        var result = await projectStatistics.GetAsync(projectId, ct);
        return result.IsFailed ? this.ToProblem(result) : Ok(ProjectStatisticsResponse.From(result.Value));
    }

    // Removes every session, answer and saved user of the project. Content is untouched.
    [HttpDelete("api/v1/projects/{projectId:guid}/results")]
    public async Task<IActionResult> DeleteProjectResults(Guid projectId, CancellationToken ct)
    {
        var result = await deleteProjectResults.DeleteAsync(projectId, ct);
        return result.IsFailed ? this.ToProblem(result) : NoContent();
    }

    [HttpGet("api/v1/questions/{questionId:guid}/statistics")]
    public async Task<ActionResult<QuestionStatisticsResponse>> GetQuestionStatistics(Guid questionId, CancellationToken ct)
    {
        var result = await questionStatistics.GetAsync(questionId, ct);
        return result.IsFailed ? this.ToProblem(result) : Ok(QuestionStatisticsResponse.From(result.Value));
    }

    // Resets one question's results (when its meaning changed and old numbers no longer apply).
    [HttpDelete("api/v1/questions/{questionId:guid}/results")]
    public async Task<IActionResult> DeleteQuestionResults(Guid questionId, CancellationToken ct)
    {
        var result = await deleteQuestionResults.DeleteAsync(questionId, ct);
        return result.IsFailed ? this.ToProblem(result) : NoContent();
    }
}
