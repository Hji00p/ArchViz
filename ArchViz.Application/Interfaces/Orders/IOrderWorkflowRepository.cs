using ArchViz.Domain.Orders;

namespace ArchViz.Application.Orders;

public interface IOrderWorkflowRepository
{
    void Add(OrderActionRequest request);

    /// <summary>Reads the order of a request so the handler can lock that order first.</summary>
    Task<int?> GetOrderIdAsync(int requestId, CancellationToken cancellationToken);

    /// <summary>Returns a tracked request so that the decision is saved.</summary>
    Task<OrderActionRequest?> GetByIdAsync(int requestId, CancellationToken cancellationToken);

    Task<bool> HasPendingAsync(
        int orderId, OrderActionKind kind, CancellationToken cancellationToken);

    /// <summary>Returns tracked pending requests so that rejecting them is saved.</summary>
    Task<IReadOnlyList<OrderActionRequest>> GetPendingAsync(
        int orderId, OrderActionKind kind, CancellationToken cancellationToken);

    /// <summary>Requests the user made, received, or that belong to an order they manage.</summary>
    Task<IReadOnlyList<OrderActionResponse>> ListForUserAsync(
        string userId, CancellationToken cancellationToken);
}
