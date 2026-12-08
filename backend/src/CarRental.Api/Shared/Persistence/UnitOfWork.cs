using CarRental.Api.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Shared.Persistence;
public sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    // Only the outer operation owns this transaction. Services called within it do not commit.
    // Retry is the caller's responsibility, using a fresh scope and a bounded idempotent operation.
    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Nested unit of work is not allowed.");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var result = await action(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            try { await transaction.RollbackAsync(CancellationToken.None); }
            finally { db.ChangeTracker.Clear(); }
            throw;
        }
    }
}
