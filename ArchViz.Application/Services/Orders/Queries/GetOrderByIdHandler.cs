using ArchViz.Application.Mappers;

namespace ArchViz.Application.Orders;

public sealed class GetOrderByIdHandler(
    IOrderRepository orders)
{
    public async Task<OrderResponse?> HandleAsync(
        int orderId,
        string clientId,
        CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);

        if (order is null || order.ClientId != clientId)
        {
            return null;
        }

        return OrderMapper.ToResponse(order);
    }
}