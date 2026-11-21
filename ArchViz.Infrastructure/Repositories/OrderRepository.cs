using ArchViz.Application.Orders;
using ArchViz.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Persistence;

public sealed class OrderRepository(
    ArchVizDbContext db) : IOrderRepository
{
    public async Task<int> AddAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        return order.Id;
    }

    public Task<Order?> GetByIdAsync(
    int id,
    CancellationToken cancellationToken)
    {
        return db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
    }

    public async Task<bool> TrySaveClaimAsync(
    Order order,
    CancellationToken cancellationToken)
    {
        var updatedRows = await db.Orders
            .Where(savedOrder =>
                savedOrder.Id == order.Id &&
                savedOrder.Status == OrderStatus.Submitted &&
                savedOrder.ManagerId == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(savedOrder => savedOrder.ManagerId, order.ManagerId)
                    .SetProperty(savedOrder => savedOrder.Status, order.Status),
                cancellationToken);

        return updatedRows == 1;
    }

    public async Task<IReadOnlyList<Order>> GetByClientIdAsync(
    string clientId,
    CancellationToken cancellationToken)
    {
        return await db.Orders
            .AsNoTracking()
            .Where(order => order.ClientId == clientId)
            .OrderByDescending(order => order.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetUnassignedAsync(
    CancellationToken cancellationToken)
    {
        return await db.Orders
            .AsNoTracking()
            .Where(order =>
                order.Status == OrderStatus.Submitted &&
                order.ManagerId == null)
            .OrderBy(order => order.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetByManagerIdAsync(
    string managerId,
    CancellationToken cancellationToken)
    {
        return await db.Orders
            .AsNoTracking()
            .Where(order => order.ManagerId == managerId)
            .OrderByDescending(order => order.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Order?> GetForUpdateAsync(
        int id,
        CancellationToken cancellationToken)
    {
        // FOR UPDATE holds the row lock until the surrounding transaction ends.
        // The entity stays tracked so that changes made by the handler are saved.
        var rows = await db.Orders
            .FromSqlInterpolated($"""SELECT * FROM "Orders" WHERE "Id" = {id} FOR UPDATE""")
            .ToListAsync(cancellationToken);

        return rows.SingleOrDefault();
    }
}