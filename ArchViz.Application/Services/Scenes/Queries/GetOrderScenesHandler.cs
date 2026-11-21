using ArchViz.Application.Orders;

namespace ArchViz.Application.Scenes;

public sealed class GetOrderScenesHandler(
    IOrderRepository orders,
    ISceneQueries scenes)
{
    public async Task<IReadOnlyList<SceneResponse>?> HandleAsync(
        int orderId,
        string managerId,
        CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(
            orderId,
            cancellationToken);

        if (order is null || order.ManagerId != managerId)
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