using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Common;

public enum SceneViewer
{
    None,
    Client,
    Manager,
    Visualizer
}

public static class SceneViewerExtensions
{
    /// <summary>Manager and active visualizer see internal data: drafts, internal revisions, scene chat.</summary>
    public static bool IsInternal(this SceneViewer viewer) =>
        viewer is SceneViewer.Manager or SceneViewer.Visualizer;
}

/// <summary>
/// Decides how the current user relates to a scene. Internal roles win when the same
/// account holds several roles, so a manager who is also a client sees the manager view.
/// </summary>
public sealed class SceneAccess(
    IOrderRepository orders,
    ISceneQueries scenes,
    ISceneAssignmentRepository assignments)
{
    public async Task<SceneViewer> ResolveAsync(
        int orderId, int sceneId, string userId, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        var scene = await scenes.GetByIdAsync(sceneId, cancellationToken);

        if (order is null || scene is null || scene.OrderId != orderId)
        {
            return SceneViewer.None;
        }

        return await ResolveAsync(order, sceneId, userId, cancellationToken);
    }

    /// <summary>Use when the order is already loaded, for example under a lock.</summary>
    public async Task<SceneViewer> ResolveAsync(
        Order order, int sceneId, string userId, CancellationToken cancellationToken)
    {
        if (order.IsManagedBy(userId))
        {
            return SceneViewer.Manager;
        }

        if (await assignments.IsActiveVisualizerAsync(sceneId, userId, cancellationToken))
        {
            return SceneViewer.Visualizer;
        }

        return order.IsOwnedBy(userId) ? SceneViewer.Client : SceneViewer.None;
    }
}
