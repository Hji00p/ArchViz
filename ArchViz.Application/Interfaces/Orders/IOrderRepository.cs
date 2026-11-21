using ArchViz.Domain.Orders;

namespace ArchViz.Application.Orders;

public interface IOrderRepository
{
    Task<IReadOnlyList<Order>> GetByManagerIdAsync(
    string managerId,
    CancellationToken cancellationToken);
    Task<int> AddAsync(
        Order order,
        CancellationToken cancellationToken);

    Task<Order?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken);


    /// <summary>Saves a claim only if the persisted order is still unassigned and submitted.</summary>
    Task<bool> TrySaveClaimAsync(
    Order order,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> GetByClientIdAsync(
    string clientId,
    CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> GetUnassignedAsync(
    CancellationToken cancellationToken);

    /// <summary>
    /// Loads a tracked order and locks its row until the current transaction ends.
    /// Always lock the order before its scenes to keep the lock order consistent.
    /// </summary>
    Task<Order?> GetForUpdateAsync(
        int id,
        CancellationToken cancellationToken);
}