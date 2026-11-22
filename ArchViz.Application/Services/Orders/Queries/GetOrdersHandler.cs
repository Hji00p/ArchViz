using ArchViz.Application.Common;
using ArchViz.Application.Mappers;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Orders;

/// <summary>Order lists and details for clients and managers.</summary>
public sealed class GetOrdersHandler(IOrderRepository orders)
{
    public async Task<PagedResponse<OrderResponse>> ListForClientAsync(
        string clientId, PageRequest page, CancellationToken cancellationToken) =>
        Map(await orders.ListByClientAsync(clientId, page, cancellationToken), OrderMapper.ToResponse);

    public async Task<PagedResponse<OrderResponse>> ListForManagerAsync(
        string managerId, PageRequest page, CancellationToken cancellationToken) =>
        Map(await orders.ListByManagerAsync(managerId, page, cancellationToken), OrderMapper.ToResponse);

    /// <summary>Free orders with a short description, so managers can choose quickly.</summary>
    public async Task<PagedResponse<OrderQueueItemResponse>> ListQueueAsync(
        PageRequest page, CancellationToken cancellationToken) =>
        Map(await orders.ListUnassignedAsync(page, cancellationToken), order => new OrderQueueItemResponse(
            order.Id,
            order.Title,
            order.Description.Length > 300 ? order.Description[..300] + "…" : order.Description));

    public async Task<OrderResponse?> GetForClientAsync(
        int orderId, string clientId, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        return order is not null && order.IsOwnedBy(clientId) ? OrderMapper.ToResponse(order) : null;
    }

    public async Task<OrderResponse?> GetForManagerAsync(
        int orderId, string managerId, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        return order is not null && order.IsManagedBy(managerId) ? OrderMapper.ToResponse(order) : null;
    }

    private static PagedResponse<T> Map<T>(PagedResponse<Order> page, Func<Order, T> map) =>
        new(page.Items.Select(map).ToList(), page.Page, page.PageSize, page.TotalCount);
}
