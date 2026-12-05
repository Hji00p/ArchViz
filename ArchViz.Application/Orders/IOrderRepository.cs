using ArchViz.Application.Common;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Orders;

public interface IOrderRepository
{
    void Add(Order order);

    Task<Order?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken);

    /// <summary>
    /// Loads a tracked order and locks its row until the current transaction ends.
    /// Always lock the order before its scenes to keep the lock order consistent.
    /// </summary>
    Task<Order?> GetForUpdateAsync(
        int id,
        CancellationToken cancellationToken);

    /// <summary>
    /// Assigns the manager in one conditional UPDATE, so of two managers claiming
    /// the same order at once only one succeeds.
    /// </summary>
    Task<bool> TryClaimAsync(
        int orderId,
        string managerId,
        CancellationToken cancellationToken);

    Task<PagedResponse<Order>> ListByClientAsync(
        string clientId,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<PagedResponse<Order>> ListByManagerAsync(
        string managerId,
        PageRequest page,
        CancellationToken cancellationToken);

    /// <summary>Submitted orders without a manager, oldest first.</summary>
    Task<PagedResponse<Order>> ListUnassignedAsync(
        PageRequest page,
        CancellationToken cancellationToken);
}
