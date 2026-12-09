using Api.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.InBoundPort.UserUseCases;
using Application.Commands.UserCommands;
using Api.Responses.UserResponses;
using Api.Requests.UserRequests;
using System.ComponentModel.DataAnnotations;

namespace Api.Controllers
{
[ApiController]
[Route("api/v1/users")]
public class UsersController(ICreateUserUseCase createUserUseCase, IGetUserUseCase getUserUseCase, IDeleteUserUseCase deleteUserUseCase, IClearQuizLeaderboardUseCase clearQuizLeaderboardUseCase, IListUsersUseCase listUsersUseCase) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost]
    public async Task<ActionResult<UserResponse>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken ct)
    {
        var command = new CreateUserCommand(
            request.SessionId,
            request.ModdedTemplateId,
            request.Nickname.FirstWordId,
            request.Nickname.SecondWordId,
            request.Nickname.Number);

        var result = await createUserUseCase.PostUserAsync(command, ct);

        if (result.IsFailed)
            return this.ToProblem(result);

        var response = UserResponse.From(result.Value);

        return Created($"/api/v1/users/{response.Id}", response);
    }

    [AllowAnonymous]
    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<UserResponse>> Get(
        Guid userId,
        CancellationToken ct)
    {
        var result = await getUserUseCase.GetAsync(userId, ct);

        if (result.IsFailed)
            return this.ToProblem(result);

        return Ok(UserResponse.From(result.Value));
    }
   
   [HttpDelete("{userId:guid}")]
   public async Task<IActionResult> Delete(Guid userId, CancellationToken ct)
    {
        var result = await deleteUserUseCase.DeleteAsync(userId, ct);

        if (result.IsFailed)
            return this.ToProblem(result);

        return NoContent();
    }


    [HttpDelete("~/api/v1/modded-templates/{moddedTemplateId:guid}/users")]
    public async Task<IActionResult> ClearLeaderboard(
    Guid moddedTemplateId,
    CancellationToken ct)
    {
        var result = await clearQuizLeaderboardUseCase.ClearAsync(
            moddedTemplateId, ct);

        if (result.IsFailed)
            return this.ToProblem(result);

        return NoContent();
    }

    // A page of saved leaderboard entries, e.g. /api/v1/users?sort=bestScore&page=1&pageSize=20
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<PagedResponse<UserResponse>>> List(
        [FromQuery] Guid? moddedTemplateId = null,

        // Only bestScore or newest; default bestScore.
        [FromQuery, RegularExpression("^(bestScore|newest)$")]
        string sort = "bestScore",

        [FromQuery, Range(1, int.MaxValue)] int page = 1,

        // 1-100 entries per page; default 20.
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await listUsersUseCase.ListAsync(
            moddedTemplateId, sort, page, pageSize, ct);

        if (result.IsFailed)
            return this.ToProblem(result);

        var entries = result.Value;

        var items = entries.Items.Select(UserResponse.From).ToList();

        // TotalCount counts all matching entries before paging (Items may hold 20 while TotalCount is 135).
        return Ok(new PagedResponse<UserResponse>(
            items,
            entries.Page,
            entries.PageSize,
            entries.TotalCount));
    }
}
}