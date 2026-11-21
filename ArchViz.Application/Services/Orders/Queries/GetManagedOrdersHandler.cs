using ArchViz.Application.Mappers;

namespace ArchViz.Application.Orders;

public sealed class GetManagedOrdersHandler(
    IOrderRepository orders)
{
    public async Task<IReadOnlyList<OrderResponse>> HandleAsync(
        string managerId,
        CancellationToken cancellationToken)
    {
        var managedOrders = await orders.GetByManagerIdAsync(
            managerId,
            cancellationToken);

        return managedOrders
            .Select(OrderMapper.ToResponse)
            .ToList();
    }
}