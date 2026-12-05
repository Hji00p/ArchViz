using ArchViz.Application.Orders;

namespace ArchViz.Application.Scenes;

/// <summary>
/// Scenes of an order for its manager and its client. The client needs the scene IDs
/// to open published renders and give feedback on them.
/// </summary>
public sealed class GetOrderScenesHandler(
    IOrderRepository orders,
    ISceneQueries scenes)
{
    public async Task<IReadOnlyList<SceneResponse>?> HandleAsync(
        int orderId,
        string userId,
        CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(
            orderId,
            cancellationToken);

        if (order is null || !(order.IsManagedBy(userId) || order.IsOwnedBy(userId)))
        {
            return null;
        }

        var orderScenes = await scenes.GetByOrderIdAsync(
            orderId,
            cancellationToken);

        return orderScenes
            .Select(scene => new SceneResponse(
                scene.Id,
                scene.OrderId,
                scene.Name,
                scene.Status.ToString()))
            .ToList();
    }
}