using ArchViz.Application.Common;
using Microsoft.EntityFrameworkCore.Storage;

namespace ArchViz.Infrastructure.Persistence;

/// <summary>
/// All repositories of one HTTP request share the same scoped DbContext,
/// so saving it here saves the changes staged by every repository.
/// </summary>
public sealed class EfUnitOfWork(ArchVizDbContext db) : IUnitOfWork
{
    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        return new EfUnitOfWorkTransaction(transaction);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        db.SaveChangesAsync(cancellationToken);

    private sealed class EfUnitOfWorkTransaction(IDbContextTransaction transaction)
        : IUnitOfWorkTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) =>
            transaction.CommitAsync(cancellationToken);

        // Disposing without a commit rolls the transaction back.
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
