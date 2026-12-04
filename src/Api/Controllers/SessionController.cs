using Api.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.InBoundPort;
using Application.InBoundPort.ISessionUseCase;
using Application.Commands.Sessions;
using Api.Responses.SessionsResponses;
using Api.Requests.SessionRequests;

namespace Api.Controllers
{
    [ApiController] 
    [AllowAnonymous]
    [Route("api/v1/sessions")]
    public class SessionController (IPostSessionAsync postSessionUsecase, IGetSessionUseCase getSessionUseCase) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<SessionResponse>> Create(
            [FromBody] SessionRequest request,
            CancellationToken ct)
        {
            var command = new CreateSessionCommand(request.ProjectId);
            var result = await postSessionUsecase.PostSessionAsync(command, ct);

            if (result.IsFailed)
                return this.ToProblem(result);

            var session = result.Value;
            var response = new SessionResponse(session.Id, session.ProjectId, session.StartedAt);

            return Created($"/api/v1/sessions/{response.Id}", response); 
        }

    [HttpGet("{sessionId:guid}")]
    public async Task<ActionResult<SessionSummaryResponse>> Get(
        Guid sessionId,
        CancellationToken ct)
    {
        var result = await getSessionUseCase.GetAsync(sessionId, ct);

        if (result.IsFailed)
            return this.ToProblem(result);

        var summary = result.Value;
        var response = new SessionSummaryResponse(
            summary.Id,
            summary.StartedAt,
            summary.TotalQuestions,
            summary.Answered,
            summary.Correct,
            summary.Percentage,
            summary.AllGuestsAveragePercentage);

        return Ok(response);
    }
    }
}