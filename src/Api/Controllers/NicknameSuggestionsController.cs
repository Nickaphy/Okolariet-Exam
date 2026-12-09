using System.ComponentModel.DataAnnotations;
using Api.Helpers;
using Api.Requests.NicknameRequests;
using Api.Responses.NicknameResponses;
using Application.Commands.NicknameCommands;
using Application.InBoundPort.NicknameUseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[AllowAnonymous]  // Public so the kiosk can show suggestions.
[Route("api/v1/nickname-suggestions")]
public class NicknameSuggestionsController(IGetSuggestionsUseCase useCase) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<NicknameWordResponse>>> Get(CancellationToken ct)
    {
        var result = await useCase.GetSuggestionsAsync(ct);
        if (result.IsFailed) 
            return this.ToProblem(result);

        return Ok(result.Value.Select(NicknameWordResponse.From));
    }
}
