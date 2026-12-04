using System.ComponentModel.DataAnnotations;
using Api.Helpers;
using Api.Requests.ProjectRequests;
using Api.Responses.ProjectResponses;
using Application.Commands.ProjectCommands;
using Application.Helpers;
using Application.InBoundPort.IProjectUseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// Receives HTTP calls, calls the right use case and translates the result to HTTP. No business rules.
[ApiController]
[Route("api/v1/projects")]
public class ProjectsController(
    IListProjectsUseCase listUseCase,
    IGetProjectUseCase getUseCase,
    ICreateProjectUseCase createUseCase,
    IUpdateProjectUseCase updateUseCase,
    IDeleteProjectUseCase deleteUseCase) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ProjectResponse>>> List(
        // [Range] limits page to at least 1 and pageSize to 1-100.
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await listUseCase.ListAsync(page, pageSize, ct);

        if (result.IsFailed) return this.ToProblem(result);

        var p = result.Value;
        return Ok(new PagedResponse<ProjectResponse>(
            p.Items.Select(ProjectResponse.From).ToList(), p.Page, p.PageSize, p.TotalCount));
    }

    [HttpGet("{projectId:guid}")]
    public async Task<ActionResult<ProjectResponse>> Get(Guid projectId, CancellationToken ct)
    {
        var result = await getUseCase.GetAsync(projectId, ct);
        if (result.IsFailed) return this.ToProblem(result);

        // ETag so the editor can send it back in If-Match when saving.
        Response.Headers.ETag = ETags.For(result.Value);
        return Ok(ProjectResponse.From(result.Value));
    }

    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> Create([FromBody] ProjectRequest request, CancellationToken ct)
    {
        var cmd = new CreateProjectCommand(request.Name, request.MainModdedTemplateId, request.Appearance?.ToDomain());
        var result = await createUseCase.CreateAsync(cmd, ct);
        if (result.IsFailed) return this.ToProblem(result);

        var response = ProjectResponse.From(result.Value);
        Response.Headers.ETag = ETags.For(result.Value);

        return Created($"/api/v1/projects/{response.Id}", response);
    }

    [HttpPut("{projectId:guid}")]
    public async Task<ActionResult<ProjectResponse>> Update(
        Guid projectId,
        [FromBody] ProjectRequest request,
        // Optional so a missing header gives 428 (the contract), not 400.
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken ct)
    {
        var cmd = new UpdateProjectCommand(projectId, request.Name, request.MainModdedTemplateId, request.Appearance?.ToDomain(), ifMatch);
        var result = await updateUseCase.UpdateAsync(cmd, ct);
        if (result.IsFailed) return this.ToProblem(result);

        Response.Headers.ETag = ETags.For(result.Value);
        return Ok(ProjectResponse.From(result.Value));
    }

    [HttpDelete("{projectId:guid}")]
    public async Task<IActionResult> Delete(Guid projectId, CancellationToken ct)
    {
        var result = await deleteUseCase.DeleteAsync(new DeleteProjectCommand(projectId), ct);

        return result.IsFailed ? this.ToProblem(result) : NoContent();
    }
}