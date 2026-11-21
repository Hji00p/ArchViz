using ArchViz.Application.Delivery;
using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

/// <summary>
/// HTTP layer for files, renders, and their review. It reads the request, calls one
/// handler, and maps the result; all business rules live in the handlers.
/// </summary>
[Authorize]
[Route("api/orders/{orderId:int}")]
public sealed class DeliveryController : ApiControllerBase
{
    private const int MaxFileBytes = 10 * 1024 * 1024;
    private const int MaxRequestBytes = MaxFileBytes + 64 * 1024;
    private const string InvalidFileMessage = "Provide a nonempty file of up to 10 MiB.";

    [Authorize(Roles = "Client")]
    [HttpPost("attachments")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileBytes)]
    public async Task<IActionResult> AddAttachment(
        int orderId, IFormFile file, [FromServices] AddAttachmentHandler handler, CancellationToken ct)
    {
        if (!IsValidFile(file))
        {
            return Problem(InvalidFileMessage, statusCode: StatusCodes.Status400BadRequest);
        }

        var result = await handler.HandleAsync(orderId, CurrentUserId, await ReadFileAsync(file, ct), ct);
        return ToActionResult(result, created: true);
    }

    [HttpGet("attachments")]
    public async Task<IActionResult> ListAttachments(
        int orderId, [FromServices] GetAttachmentsHandler handler, CancellationToken ct)
    {
        var files = await handler.ListAsync(orderId, CurrentUserId, ct);
        return files is null ? NotFound() : Ok(files);
    }

    [HttpGet("attachments/{attachmentId:int}/file")]
    public async Task<IActionResult> DownloadAttachment(
        int orderId, int attachmentId, [FromServices] GetAttachmentsHandler handler, CancellationToken ct)
    {
        var file = await handler.DownloadAsync(orderId, attachmentId, CurrentUserId, ct);
        return ToFile(file);
    }

    [Authorize(Roles = "Visualizer")]
    [HttpPost("scenes/{sceneId:int}/renders")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileBytes)]
    public async Task<IActionResult> AddRender(
        int orderId, int sceneId, IFormFile file, [FromServices] AddRenderHandler handler, CancellationToken ct)
    {
        if (!IsValidFile(file))
        {
            return Problem(InvalidFileMessage, statusCode: StatusCodes.Status400BadRequest);
        }

        var result = await handler.HandleAsync(
            orderId, sceneId, CurrentUserId, await ReadFileAsync(file, ct), ct);
        return ToActionResult(result, created: true);
    }

    [HttpGet("scenes/{sceneId:int}/renders")]
    public async Task<IActionResult> ListRenders(
        int orderId, int sceneId, [FromServices] GetRendersHandler handler, CancellationToken ct)
    {
        var renders = await handler.ListAsync(orderId, sceneId, CurrentUserId, ct);
        return renders is null ? NotFound() : Ok(renders);
    }

    [HttpGet("scenes/{sceneId:int}/renders/{renderId:int}/file")]
    public async Task<IActionResult> DownloadRender(
        int orderId, int sceneId, int renderId, [FromServices] GetRendersHandler handler, CancellationToken ct)
    {
        var file = await handler.DownloadAsync(orderId, sceneId, renderId, CurrentUserId, ct);
        return ToFile(file);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("scenes/{sceneId:int}/renders/{renderId:int}/publish")]
    public async Task<IActionResult> Publish(
        int orderId, int sceneId, int renderId, [FromServices] RenderReviewHandler handler, CancellationToken ct)
    {
        var result = await handler.PublishAsync(orderId, sceneId, renderId, CurrentUserId, ct);
        return ToActionResult(result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("scenes/{sceneId:int}/renders/{renderId:int}/internal-revisions")]
    public async Task<IActionResult> RequestInternalChanges(
        int orderId, int sceneId, int renderId, RequestRenderChanges request,
        [FromServices] RenderReviewHandler handler, CancellationToken ct)
    {
        var result = await handler.RequestInternalChangesAsync(
            orderId, sceneId, renderId, CurrentUserId, request.Comment, ct);
        return ToActionResult(result, created: true);
    }

    [Authorize(Roles = "Client")]
    [HttpPost("scenes/{sceneId:int}/renders/{renderId:int}/accept")]
    public async Task<IActionResult> Accept(
        int orderId, int sceneId, int renderId, [FromServices] RenderReviewHandler handler, CancellationToken ct)
    {
        var result = await handler.AcceptAsync(orderId, sceneId, renderId, CurrentUserId, ct);
        return ToActionResult(result);
    }

    [Authorize(Roles = "Client")]
    [HttpPost("scenes/{sceneId:int}/renders/{renderId:int}/revisions")]
    public async Task<IActionResult> RequestClientChanges(
        int orderId, int sceneId, int renderId, RequestRenderChanges request,
        [FromServices] RenderReviewHandler handler, CancellationToken ct)
    {
        var result = await handler.RequestClientChangesAsync(
            orderId, sceneId, renderId, CurrentUserId, request.Comment, ct);
        return ToActionResult(result, created: true);
    }

    [HttpGet("scenes/{sceneId:int}/revisions")]
    public async Task<IActionResult> ListRevisions(
        int orderId, int sceneId, [FromServices] GetRendersHandler handler, CancellationToken ct)
    {
        var revisions = await handler.ListRevisionsAsync(orderId, sceneId, CurrentUserId, ct);
        return revisions is null ? NotFound() : Ok(revisions);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("scenes/{sceneId:int}/revisions/{revisionId:int}/classify")]
    public async Task<IActionResult> Classify(
        int orderId, int sceneId, int revisionId, ClassifyRevision request,
        [FromServices] ClassifyRevisionHandler handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            orderId, sceneId, revisionId, CurrentUserId,
            request.Classification, request.Reason, request.Requirements, ct);
        return ToActionResult(result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("scenes/{sceneId:int}/close")]
    public async Task<IActionResult> CloseScene(
        int orderId, int sceneId, [FromServices] CloseSceneHandler handler, CancellationToken ct)
    {
        return ToActionResult(await handler.HandleAsync(orderId, sceneId, CurrentUserId, ct));
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("complete")]
    public async Task<IActionResult> CompleteOrder(
        int orderId, [FromServices] CompleteOrderHandler handler, CancellationToken ct)
    {
        return ToActionResult(await handler.HandleAsync(orderId, CurrentUserId, ct));
    }

    private IActionResult ToFile(DeliveryFile? file) =>
        file is null ? NotFound() : File(file.Content, "application/octet-stream", file.Name);

    private static bool IsValidFile(IFormFile file) =>
        file.Length is > 0 and <= MaxFileBytes &&
        FileName(file) is { Length: > 0 and <= 200 } name &&
        !name.Any(char.IsControl);

    private static string FileName(IFormFile file) =>
        Path.GetFileName(file.FileName.Replace('\\', '/')).Trim();

    private static async Task<DeliveryFile> ReadFileAsync(IFormFile file, CancellationToken ct)
    {
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        return new DeliveryFile(FileName(file), buffer.ToArray());
    }
}
