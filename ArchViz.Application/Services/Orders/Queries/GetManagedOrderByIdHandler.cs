using ArchViz.Application.Mappers;

namespace ArchViz.Application.Orders;

public sealed class GetManagedOrderByIdHandler(
    IOrderRepository orders)
{
    public async Task<OrderResponse?> HandleAsync(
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

        return OrderMapper.ToResponse(order);
    }
}