using System.ComponentModel.DataAnnotations;
using Api.Helpers;
using Api.Responses.AssetResponses;
using Application.Commands.AssetCommands;
using Application.InBoundPort.IAssetUseCases;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    // Media files used by templates, questions and answers. Admin only, except Get: the kiosk loads media without logging in.
    [ApiController]
    [Route("api/v1/assets")]
    public class AssetsController(
        IListAssetsUseCase listAssetsUseCase,
        IUploadAssetUseCase uploadAssetUseCase,
        IGetAssetUseCase getAssetUseCase,
        IDeleteAssetUseCase deleteAssetUseCase) : ControllerBase
    {
        private const long MaxUploadBytes = 500_000_000; // The biggest kind (video); the use case checks the real limit per kind.

        [HttpGet]
        public async Task<ActionResult<PagedResponse<AssetResponse>>> List(
            [FromQuery] AssetKind? kind,
            [FromQuery, Range(1, int.MaxValue)] int page = 1,
            [FromQuery, Range(1, 100)] int pageSize = 20,
            CancellationToken ct = default)
        {
            var result = await listAssetsUseCase.ListAsync(kind, page, pageSize, ct);
            if (result.IsFailed)
                return this.ToProblem(result);

            var p = result.Value;
            return Ok(new PagedResponse<AssetResponse>(
                p.Items.Select(AssetResponse.From).ToList(), p.Page, p.PageSize, p.TotalCount));
        }

        [HttpPost] // Sent as multipart/form-data, so there is no Request record.
        [RequestSizeLimit(MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
        public async Task<ActionResult<AssetResponse>> Upload(IFormFile file, CancellationToken ct) // The parameter must be called "file": that's the name Refit sends.
        {
            await using var stream = file.OpenReadStream();
            var result = await uploadAssetUseCase.UploadAsync(
                new UploadAssetCommand(stream, file.FileName, file.ContentType, file.Length), ct);
            if (result.IsFailed)
                return this.ToProblem(result);

            var response = AssetResponse.From(result.Value);
            return CreatedAtAction(nameof(Get), new { assetId = response.Id }, response);
        }

        [HttpGet("{assetId:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> Get(Guid assetId, CancellationToken ct)
        {
            var result = await getAssetUseCase.GetAsync(assetId, ct);
            if (result.IsFailed)
                return this.ToProblem(result);

            var (asset, content) = result.Value;

            // Files never change, so the browser may cache them forever; nosniff stops it guessing another file type.
            Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            Response.Headers.XContentTypeOptions = "nosniff";

            // enableRangeProcessing lets video/audio seek; File(...) closes the stream.
            return File(content, asset.ContentType, enableRangeProcessing: true);
        }

        [HttpDelete("{assetId:guid}")] // 409 if a question, answer or page still uses it
        public async Task<IActionResult> Delete(Guid assetId, CancellationToken ct)
        {
            var result = await deleteAssetUseCase.DeleteAsync(new DeleteAssetCommand(assetId), ct);
            return result.IsFailed ? this.ToProblem(result) : NoContent();
        }
    }
}
