using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Delivery;

/// <summary>
/// Review steps of a render version. Each public method is one use case; they share
/// loading, locking, and permission checks. A new review step is a new method,
/// so the existing ones do not change.
/// </summary>
public sealed class RenderReviewHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    IDeliveryRepository delivery,
    IUnitOfWork unitOfWork)
{
    /// <summary>Manager shows an internally reviewed render to the client.</summary>
    public Task<OperationResult> PublishAsync(
        int orderId, int sceneId, int renderId, string managerId,
        CancellationToken cancellationToken) =>
        ReviewAsync(orderId, sceneId, renderId, managerId, Reviewer.Manager, (scene, render) =>
        {
            render.Publish(managerId);
            scene.PublishRender();
            return null;
        }, cancellationToken);

    /// <summary>Manager returns the render to the visualizer before the client sees it.</summary>
    public Task<OperationResult> RequestInternalChangesAsync(
        int orderId, int sceneId, int renderId, string managerId, string comment,
        CancellationToken cancellationToken) =>
        ReviewAsync(orderId, sceneId, renderId, managerId, Reviewer.Manager, (scene, render) =>
        {
            render.RequestChanges(internalReview: true);
            scene.ReturnFromInternalReview();
            return new RevisionRequest(render.Id, managerId, comment, isInternal: true);
        }, cancellationToken);

    /// <summary>Client accepts a published render.</summary>
    public Task<OperationResult> AcceptAsync(
        int orderId, int sceneId, int renderId, string clientId,
        CancellationToken cancellationToken) =>
        ReviewAsync(orderId, sceneId, renderId, clientId, Reviewer.Client, (scene, render) =>
        {
            render.Accept(clientId);
            scene.AcceptRender();
            return null;
        }, cancellationToken);

    /// <summary>Client asks for changes; the manager classifies the request later.</summary>
    public Task<OperationResult> RequestClientChangesAsync(
        int orderId, int sceneId, int renderId, string clientId, string comment,
        CancellationToken cancellationToken) =>
        ReviewAsync(orderId, sceneId, renderId, clientId, Reviewer.Client, (scene, render) =>
        {
            render.RequestChanges(internalReview: false);
            scene.ReturnFromClientReview();
            return new RevisionRequest(render.Id, clientId, comment, isInternal: false);
        }, cancellationToken);

    private enum Reviewer { Manager, Client }

    private async Task<OperationResult> ReviewAsync(
        int orderId, int sceneId, int renderId, string userId, Reviewer reviewer,
        Func<Scene, RenderVersion, RevisionRequest?> apply,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        var canReview = reviewer == Reviewer.Manager
            ? order?.IsManagedBy(userId) == true
            : order?.IsOwnedBy(userId) == true;

        if (order is null || !canReview)
        {
            return OperationResult.NotFound();
        }

        var scene = await scenes.GetForUpdateAsync(orderId, sceneId, cancellationToken);
        var render = await delivery.GetRenderAsync(sceneId, renderId, cancellationToken);

        // Clients must not learn that unpublished renders exist.
        if (scene is null || render is null ||
            (reviewer == Reviewer.Client && render.PublishedAt is null))
        {
            return OperationResult.NotFound();
        }

        var (expectedScene, expectedRender) = reviewer == Reviewer.Manager
            ? (SceneStatus.InternalReview, RenderStatus.InternalReview)
            : (SceneStatus.ClientReview, RenderStatus.Published);

        if (!order.IsOpen || scene.Status != expectedScene || render.Status != expectedRender)
        {
            return OperationResult.Conflict("This render cannot be reviewed in its current state.");
        }

        var revision = apply(scene, render);
        if (revision is not null)
        {
            delivery.AddRevision(revision);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return OperationResult.Success(revision?.Id);
    }
}
