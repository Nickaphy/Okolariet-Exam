using Api.Helpers;
using Api.Requests.SessionRequests;
using Api.Responses.SessionResponses;
using Application.Commands.SessionCommands;
using Application.InBoundPort.SessionUseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("api/v1/sessions")]
    public class SessionsController(ICreateSessionUseCase createSessionUseCase, IGetSessionUseCase getSessionUseCase) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<SessionResponse>> Create([FromBody] SessionRequest request, CancellationToken ct)
        {
            var result = await createSessionUseCase.CreateAsync(new CreateSessionCommand(request.ProjectId, request.VersionNumber), ct);
            if (result.IsFailed)
                return this.ToProblem(result);

            var session = result.Value;
            var response = new SessionResponse(session.Id, session.ProjectId, session.VersionNumber, session.StartedAt);
            return Created($"/api/v1/sessions/{response.Id}", response);
        }

        [HttpGet("{sessionId:guid}")]
        public async Task<ActionResult<SessionSummaryResponse>> Get(Guid sessionId, CancellationToken ct)
        {
            var result = await getSessionUseCase.GetAsync(sessionId, ct);
            if (result.IsFailed)
                return this.ToProblem(result);

            var summary = result.Value;
            return Ok(new SessionSummaryResponse(
                summary.Id,
                summary.StartedAt,
                summary.TotalQuestions,
                summary.Answered,
                summary.Correct,
                summary.Percentage,
                summary.AllGuestsAveragePercentage));
        }
    }
}
