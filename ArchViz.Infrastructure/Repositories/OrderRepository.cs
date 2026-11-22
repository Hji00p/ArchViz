using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Persistence;

public sealed class OrderRepository(ArchVizDbContext db) : IOrderRepository
{
    public void Add(Order order) => db.Orders.Add(order);

    public Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
    }

    public async Task<Order?> GetForUpdateAsync(int id, CancellationToken cancellationToken)
    {
        // FOR UPDATE holds the row lock until the surrounding transaction ends.
        // The entity stays tracked so that changes made by the handler are saved.
        var rows = await db.Orders
            .FromSqlInterpolated($"""SELECT * FROM "Orders" WHERE "Id" = {id} FOR UPDATE""")
            .ToListAsync(cancellationToken);

        return rows.SingleOrDefault();
    }

    public async Task<bool> TryClaimAsync(int orderId, string managerId, CancellationToken cancellationToken)
    {
        var updatedRows = await db.Orders
            .Where(order =>
                order.Id == orderId &&
                order.Status == OrderStatus.Submitted &&
                order.ManagerId == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(order => order.ManagerId, managerId)
                    .SetProperty(order => order.Status, OrderStatus.InPlanning),
                cancellationToken);

        return updatedRows == 1;
    }

    public Task<PagedResponse<Order>> ListByClientAsync(
        string clientId, PageRequest page, CancellationToken cancellationToken) =>
        PageAsync(db.Orders.Where(order => order.ClientId == clientId)
            .OrderByDescending(order => order.Id), page, cancellationToken);

    public Task<PagedResponse<Order>> ListByManagerAsync(
        string managerId, PageRequest page, CancellationToken cancellationToken) =>
        PageAsync(db.Orders.Where(order => order.ManagerId == managerId)
            .OrderByDescending(order => order.Id), page, cancellationToken);

    public Task<PagedResponse<Order>> ListUnassignedAsync(
        PageRequest page, CancellationToken cancellationToken) =>
        PageAsync(db.Orders.Where(order => order.Status == OrderStatus.Submitted && order.ManagerId == null)
            .OrderBy(order => order.Id), page, cancellationToken);

    private static async Task<PagedResponse<Order>> PageAsync(
        IOrderedQueryable<Order> query, PageRequest page, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query.AsNoTracking()
            .Skip(page.Skip)
            .Take(page.Size)
            .ToListAsync(cancellationToken);

        return new PagedResponse<Order>(items, page.Page, page.Size, total);
    }
}
