using Api.Helpers;
using Api.Requests.AnswerRequests;
using Api.Responses.AnswerResponses;
using Application.Commands.AnswerCommands;
using Application.InBoundPort.IAnswerUseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    // Creating an answer goes through /questions/{id}/answers; update and delete use /answers/{id}.
    [ApiController]
    [Route("api/v1")]
    public class AnswersController(
        ICreateAnswerUseCase createAnswerUseCase,
        IUpdateAnswerUseCase updateAnswerUseCase,
        IDeleteAnswerUseCase deleteAnswerUseCase) : ControllerBase
    {
        [HttpPost("questions/{questionId:guid}/answers")]
        public async Task<ActionResult<AnswerResponse>> Create(Guid questionId, [FromBody] AnswerRequest request, CancellationToken ct)
        {
            var result = await createAnswerUseCase.CreateAsync(
                new CreateAnswerCommand(questionId, request.Text, request.AssetId, request.IsCorrect, request.SortOrder), ct);
            if (result.IsFailed)
                return this.ToProblem(result);

            var response = AnswerResponse.From(result.Value);
            // There is no GET /answers/{id}, so Location points at the question.
            return Created($"/api/v1/questions/{questionId}", response);
        }

        [HttpPut("answers/{answerId:guid}")]
        public async Task<ActionResult<AnswerResponse>> Update(Guid answerId, [FromBody] AnswerRequest request, CancellationToken ct)
        {
            var result = await updateAnswerUseCase.UpdateAsync(
                new UpdateAnswerCommand(answerId, request.Text, request.AssetId, request.IsCorrect, request.SortOrder), ct);
            return result.IsFailed ? this.ToProblem(result) : Ok(AnswerResponse.From(result.Value));
        }

        [HttpDelete("answers/{answerId:guid}")]
        public async Task<IActionResult> Delete(Guid answerId, CancellationToken ct)
        {
            var result = await deleteAnswerUseCase.DeleteAsync(new DeleteAnswerCommand(answerId), ct);
            return result.IsFailed ? this.ToProblem(result) : NoContent();
        }
    }
}
