using Api.Helpers;
using Api.Responses.TemplateResponses;
using Application.InBoundPort.ITemplateUseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    // Read-only: the editor builds its forms from the template definitions.
    [ApiController]
    [Route("api/v1/templates")]
    public class TemplatesController(
        IListTemplatesUseCase listTemplatesUseCase,
        IGetTemplateUseCase getTemplateUseCase) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TemplateResponse>>> List(CancellationToken ct)
        {
            var result = await listTemplatesUseCase.ListAsync(ct);
            return result.IsFailed ? this.ToProblem(result) : Ok(result.Value.Select(TemplateResponse.From));
        }

        [HttpGet("{templateType}")]   // No :guid: the key is text like "menu-buttons".
        public async Task<ActionResult<TemplateResponse>> Get(string templateType, CancellationToken ct)
        {
            var result = await getTemplateUseCase.GetAsync(templateType, ct);
            return result.IsFailed ? this.ToProblem(result) : Ok(TemplateResponse.From(result.Value));
        }
    }
}