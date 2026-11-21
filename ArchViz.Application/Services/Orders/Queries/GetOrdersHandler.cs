using ArchViz.Application.Mappers;

namespace ArchViz.Application.Orders;

public sealed class GetOrdersHandler(
    IOrderRepository orders)
{
    public async Task<IReadOnlyList<OrderResponse>> HandleAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        var clientOrders = await orders.GetByClientIdAsync(
            clientId,
            cancellationToken);

        return clientOrders
            .Select(OrderMapper.ToResponse)
            .ToList();
    }
}