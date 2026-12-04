using Api.Helpers;
using Api.Requests.ItemRequests;
using Api.Responses.ModdedTemplateResponses;
using Application.Commands.ModdedTemplateCommands;
using Application.InBoundPort.IModdedTemplateUseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    [ApiController]
    [Route("api/v1/modded-templates/{moddedTemplateId:guid}/items")]
    public class ItemsController(
        ISetItemUseCase setItemUseCase,
        IClearItemUseCase clearItemUseCase) : ControllerBase
    {
        [HttpPut("{slotKey}")]   // No :guid: slotKey is text like "button1".
        public async Task<ActionResult<ModdedTemplateItemResponse>> SetItem(Guid moddedTemplateId, string slotKey,
            [FromBody] SetItemRequest request, CancellationToken ct)
        {
            var result = await setItemUseCase.SetItemAsync(
                new SetItemCommand(moddedTemplateId, slotKey, request.Text, request.AssetId, request.TargetModdedTemplateId), ct);
            if (result.IsFailed)
                return this.ToProblem(result);

            var response = ModdedTemplateItemResponse.From(result.Value.Item);
            if (result.Value.Created)
                return Created($"/api/v1/modded-templates/{moddedTemplateId}/items/{slotKey}", response);

            return Ok(response);
        }

        [HttpDelete("{slotKey}")]
        public async Task<IActionResult> ClearItem(Guid moddedTemplateId, string slotKey, CancellationToken ct)
        {
            var result = await clearItemUseCase.ClearItemAsync(new ClearItemCommand(moddedTemplateId, slotKey), ct);
            return result.IsFailed ? this.ToProblem(result) : NoContent();
        }
    }
}