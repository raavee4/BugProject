using BugProject.Application;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace BugProject.Infrastructure.Persistence;

public sealed class UnitOfWork(StockFlowDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var result = await operation(ct);
        await transaction.CommitAsync(ct);
        return result;
    }
}
