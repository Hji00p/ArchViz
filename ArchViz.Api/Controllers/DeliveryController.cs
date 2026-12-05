using ArchViz.Application.Common;
using ArchViz.Application.Delivery;
using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using ArchViz.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchViz.Api.Controllers;

/// <summary>
/// HTTP layer for files, renders, and their review. It reads the request, calls one
/// handler, and maps the result; all business rules, including file checks, live in the handlers.
/// </summary>
[Authorize]
[Route("api/orders/{orderId:int}")]
public sealed class DeliveryController : ApiControllerBase
{
    // Multipart overhead on top of the largest allowed file.
    private const long FormOverhead = 1024 * 1024;

    [Authorize(Roles = Roles.Client)]
    [HttpPost("attachments")]
    [RequestSizeLimit(FilePolicy.MaxAttachmentBytes + FormOverhead)]
    [RequestFormLimits(MultipartBodyLengthLimit = FilePolicy.MaxAttachmentBytes + FormOverhead)]
    public async Task<IActionResult> AddAttachment(
        int orderId, IFormFile file, [FromServices] AddAttachmentHandler handler, CancellationToken ct)
    {
        await using var content = file.OpenReadStream();
        var result = await handler.HandleAsync(orderId, CurrentUserId, ToUpload(file, content), ct);
        return ToActionResult(result, created: true);
    }

    [HttpGet("attachments")]
    public async Task<IActionResult> ListAttachments(
        int orderId, [FromServices] GetAttachmentsHandler handler, CancellationToken ct) =>
        OkOrNotFound(await handler.ListAsync(orderId, CurrentUserId, ct));

    [HttpGet("attachments/{attachmentId:int}/file")]
    public async Task<IActionResult> DownloadAttachment(
        int orderId, int attachmentId, [FromServices] GetAttachmentsHandler handler, CancellationToken ct) =>
        ToFile(await handler.DownloadAsync(orderId, attachmentId, CurrentUserId, ct));

    [Authorize(Roles = Roles.Visualizer)]
    [HttpPost("scenes/{sceneId:int}/renders")]
    [RequestSizeLimit(FilePolicy.MaxRenderBytes + FormOverhead)]
    [RequestFormLimits(MultipartBodyLengthLimit = FilePolicy.MaxRenderBytes + FormOverhead)]
    public async Task<IActionResult> AddRender(
        int orderId, int sceneId, IFormFile file, [FromServices] AddRenderHandler handler, CancellationToken ct)
    {
        await using var content = file.OpenReadStream();
        var result = await handler.HandleAsync(orderId, sceneId, CurrentUserId, ToUpload(file, content), ct);
        return ToActionResult(result, created: true);
    }

    [HttpGet("scenes/{sceneId:int}/renders")]
    public async Task<IActionResult> ListRenders(
        int orderId, int sceneId, [FromServices] GetRendersHandler handler, CancellationToken ct) =>
        OkOrNotFound(await handler.ListAsync(orderId, sceneId, CurrentUserId, ct));

    [HttpGet("scenes/{sceneId:int}/renders/{renderId:int}/file")]
    public async Task<IActionResult> DownloadRender(
        int orderId, int sceneId, int renderId, [FromServices] GetRendersHandler handler, CancellationToken ct) =>
        ToFile(await handler.DownloadAsync(orderId, sceneId, renderId, CurrentUserId, ct));

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("scenes/{sceneId:int}/renders/{renderId:int}/publish")]
    public async Task<IActionResult> Publish(
        int orderId, int sceneId, int renderId, [FromServices] RenderReviewHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.PublishAsync(orderId, sceneId, renderId, CurrentUserId, ct));

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("scenes/{sceneId:int}/renders/{renderId:int}/internal-revisions")]
    public async Task<IActionResult> RequestInternalChanges(
        int orderId, int sceneId, int renderId, RequestRenderChanges request,
        [FromServices] RenderReviewHandler handler, CancellationToken ct) =>
        ToActionResult(
            await handler.RequestInternalChangesAsync(orderId, sceneId, renderId, CurrentUserId, request.Comment, ct),
            created: true);

    [Authorize(Roles = Roles.Client)]
    [HttpPost("scenes/{sceneId:int}/renders/{renderId:int}/accept")]
    public async Task<IActionResult> Accept(
        int orderId, int sceneId, int renderId, [FromServices] RenderReviewHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.AcceptAsync(orderId, sceneId, renderId, CurrentUserId, ct));

    [Authorize(Roles = Roles.Client)]
    [HttpPost("scenes/{sceneId:int}/renders/{renderId:int}/revisions")]
    public async Task<IActionResult> RequestClientChanges(
        int orderId, int sceneId, int renderId, RequestRenderChanges request,
        [FromServices] RenderReviewHandler handler, CancellationToken ct) =>
        ToActionResult(
            await handler.RequestClientChangesAsync(orderId, sceneId, renderId, CurrentUserId, request.Comment, ct),
            created: true);

    [HttpGet("scenes/{sceneId:int}/revisions")]
    public async Task<IActionResult> ListRevisions(
        int orderId, int sceneId, [FromServices] GetRendersHandler handler, CancellationToken ct) =>
        OkOrNotFound(await handler.ListRevisionsAsync(orderId, sceneId, CurrentUserId, ct));

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("scenes/{sceneId:int}/revisions/{revisionId:int}/classify")]
    public async Task<IActionResult> Classify(
        int orderId, int sceneId, int revisionId, ClassifyRevision request,
        [FromServices] ClassifyRevisionHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(
            orderId, sceneId, revisionId, CurrentUserId,
            request.Classification, request.Reason, request.Requirements, ct));

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("scenes/{sceneId:int}/close")]
    public async Task<IActionResult> CloseScene(
        int orderId, int sceneId, [FromServices] CloseSceneHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(orderId, sceneId, CurrentUserId, ct));

    [Authorize(Roles = Roles.Manager)]
    [HttpPost("complete")]
    public async Task<IActionResult> CompleteOrder(
        int orderId, [FromServices] CompleteOrderHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(orderId, CurrentUserId, ct));

    /// <summary>Keeps only the file name: browsers may send a full client path.</summary>
    private static FileUpload ToUpload(IFormFile file, Stream content) =>
        new(Path.GetFileName(file.FileName.Replace('\\', '/')).Trim(), file.Length, content);
}
