using Api.Helpers;
using Api.Responses.VersionResponses;
using Application.InBoundPort.IVersionUseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// Receives HTTP calls, calls the right use case and translates the result to HTTP.
[ApiController]
// All endpoints require Admin unless marked [AllowAnonymous].
[Route("api/v1/projects/{projectId:guid}/versions")]
public class VersionsController(
    IListVersionsUseCase listUseCase,
    IPublishVersionUseCase publishUseCase,
    IGetLatestVersionUseCase latestUseCase,
    IGetDraftVersionUseCase draftUseCase) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<VersionSummaryResponse>>> List(Guid projectId, CancellationToken ct)
    {
        var result = await listUseCase.ListAsync(projectId, ct);
        return result.IsFailed ? this.ToProblem(result) : Ok(result.Value.Select(VersionSummaryResponse.From));
    }

    [HttpPost]
    public async Task<ActionResult<VersionSummaryResponse>> Publish(Guid projectId, CancellationToken ct)
    {
        var result = await publishUseCase.PublishAsync(projectId, ct);
        // 404 if the project doesn't exist, 422 if it can't be published.
        if (result.IsFailed) return this.ToProblem(result);

        var response = VersionSummaryResponse.From(result.Value);
        return Created($"/api/v1/projects/{projectId}/versions/{response.VersionNumber}", response);
    }

    // Open to everyone: the kiosk isn't logged in.
    [AllowAnonymous]
    [HttpGet("latest")]
    public async Task<ActionResult<PublishedVersionResponse>> GetLatest(Guid projectId, CancellationToken ct)
    {
        var result = await latestUseCase.GetLatestAsync(projectId, ct);
        if (result.IsFailed) return this.ToProblem(result);

        var v = result.Value;

        // The ETag identifies this exact version. The client sends it back in If-None-Match;
        // if unchanged we answer 304 with no body.
        var etag = $"\"{v.ProjectId}-{v.VersionNumber}\"";
        if (Request.Headers.IfNoneMatch == etag) return StatusCode(StatusCodes.Status304NotModified);

        Response.Headers.ETag = etag;
        // "no-cache" doesn't mean "don't store": the browser may reuse the response but must ask the server first.
        Response.Headers.CacheControl = "no-cache";
        return Ok(PublishedVersionResponse.From(v.ProjectId, v.VersionNumber, v.PublishedAt, v.Snapshot));
    }

    // Preview. Admin only, since [AllowAnonymous] isn't set.
    [HttpGet("draft")]
    public async Task<ActionResult<PublishedVersionResponse>> GetDraft(Guid projectId, CancellationToken ct)
    {
        var result = await draftUseCase.GetDraftAsync(projectId, ct);

        // Version number 0 and no date mark a preview, not a stored version.
        return result.IsFailed
            ? this.ToProblem(result)
            : Ok(PublishedVersionResponse.From(projectId, 0, null, result.Value));
    }
}