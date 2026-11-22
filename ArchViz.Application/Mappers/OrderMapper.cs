using ArchViz.Application.Orders;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Mappers;

internal static class OrderMapper
{
    public static OrderResponse ToResponse(Order order) =>
        new(order.Id, order.Title, order.Description, order.Status.ToString(),
            order.ManagerId, order.CompletedAt);
}
