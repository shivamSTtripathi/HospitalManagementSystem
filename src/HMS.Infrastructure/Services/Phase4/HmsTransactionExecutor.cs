using System.Data;
using HMS.Application.Common.Exceptions;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HMS.Infrastructure.Services.Phase4;

/// <summary>
/// Executes multi-table operations inside a serializable transaction with deadlock retry and
/// unique constraint conflict translation.
/// </summary>
public sealed class HmsTransactionExecutor : ITransactionExecutor
{
    private const int MaxTransientConcurrencyRetries = 8;
    private readonly HmsDbContext _dbContext;

    public HmsTransactionExecutor(HmsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        if (_dbContext.Database.CurrentTransaction is not null)
        {
            return await operation(cancellationToken);
        }

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var strategy = _dbContext.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var tx = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
                    try
                    {
                        var result = await operation(cancellationToken);
                        await tx.CommitAsync(cancellationToken);
                        return result;
                    }
                    catch
                    {
                        await tx.RollbackAsync(CancellationToken.None);
                        throw;
                    }
                });
            }
            catch (Exception ex) when ((IsSqlDeadlock(ex) || ex is DbUpdateConcurrencyException) && attempt < MaxTransientConcurrencyRetries)
            {
                _dbContext.ChangeTracker.Clear();
                await Task.Delay(Random.Shared.Next(15, 60) * attempt, cancellationToken);
            }
            catch (DbUpdateException ex) when (IsSqlUniqueViolation(ex))
            {
                _dbContext.ChangeTracker.Clear();
                throw new ConflictException(
                    "A conflicting record was created concurrently by another request. Please refresh and try again.",
                    "CONCURRENT_CONFLICT");
            }
        }
    }

    public Task ExecuteSerializableAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async ct =>
        {
            await operation(ct);
            return true;
        }, cancellationToken);

    private static bool IsSqlDeadlock(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlEx && sqlEx.Number == 1205)
                return true;
        }

        return false;
    }

    private static bool IsSqlUniqueViolation(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
                return true;
        }

        return false;
    }
}
