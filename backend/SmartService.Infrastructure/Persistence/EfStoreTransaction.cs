using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SmartService.Application.Common;

namespace SmartService.Infrastructure.Persistence;

internal sealed class EfStoreTransaction : IStoreTransaction
{
    private readonly IDbContextTransaction? _transaction;

    private EfStoreTransaction(IDbContextTransaction? transaction)
    {
        _transaction = transaction;
    }

    /// <summary>
    /// Joins the caller's transaction when one is already open, so only the outermost scope commits.
    /// </summary>
    public static async Task<IStoreTransaction> BeginAsync(DbContext dbContext, CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is not null)
        {
            return new EfStoreTransaction(null);
        }

        return new EfStoreTransaction(await dbContext.Database.BeginTransactionAsync(cancellationToken));
    }

    public Task CommitAsync(CancellationToken cancellationToken)
    {
        return _transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        return _transaction?.DisposeAsync() ?? ValueTask.CompletedTask;
    }
}

internal static class SqlErrors
{
    public static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
