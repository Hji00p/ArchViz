namespace ArchViz.Application.Orders;

public sealed class GetOrderQueueHandler(
    IOrderRepository orders)
{
    public async Task<IReadOnlyList<OrderQueueItemResponse>> HandleAsync(
        CancellationToken cancellationToken)
    {
        var queue = await orders.GetUnassignedAsync(cancellationToken);

        return queue
            .Select(order => new OrderQueueItemResponse(
                order.Id,
                order.Title,
                order.Description.Length > 300
                    ? order.Description[..300] + "…"
                    : order.Description))
            .ToList();
    }
}