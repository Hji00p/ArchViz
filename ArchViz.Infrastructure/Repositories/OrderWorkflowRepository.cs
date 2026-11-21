using ArchViz.Application.Orders;
using ArchViz.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Persistence;

public sealed class OrderWorkflowRepository(ArchVizDbContext db) : IOrderWorkflowRepository
{
    public void Add(OrderActionRequest request) => db.OrderActionRequests.Add(request);

    public Task<int?> GetOrderIdAsync(int requestId, CancellationToken cancellationToken)
    {
        return db.OrderActionRequests
            .Where(request => request.Id == requestId)
            .Select(request => (int?)request.OrderId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<OrderActionRequest?> GetByIdAsync(int requestId, CancellationToken cancellationToken)
    {
        return db.OrderActionRequests.SingleOrDefaultAsync(
            request => request.Id == requestId, cancellationToken);
    }

    public Task<bool> HasPendingAsync(
        int orderId, OrderActionKind kind, CancellationToken cancellationToken)
    {
        return Pending(orderId, kind).AnyAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrderActionRequest>> GetPendingAsync(
        int orderId, OrderActionKind kind, CancellationToken cancellationToken)
    {
        return await Pending(orderId, kind).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrderActionResponse>> ListForUserAsync(
        string userId, CancellationToken cancellationToken)
    {
        var rows = await db.OrderActionRequests
            .AsNoTracking()
            .Where(request =>
                request.RequestedById == userId ||
                request.TargetManagerId == userId ||
                db.Orders.Any(order => order.Id == request.OrderId && order.ManagerId == userId))
            .OrderByDescending(request => request.Id)
            .ToListAsync(cancellationToken);

        return rows.Select(request => new OrderActionResponse(
                request.Id, request.OrderId, request.Kind.ToString(), request.Status.ToString(),
                request.RequestedById, request.TargetManagerId, request.Reason,
                request.RequestedAt, request.DecidedAt))
            .ToArray();
    }

    private IQueryable<OrderActionRequest> Pending(int orderId, OrderActionKind kind) =>
        db.OrderActionRequests.Where(request =>
            request.OrderId == orderId &&
            request.Kind == kind &&
            request.Status == OrderActionStatus.Pending);
}
