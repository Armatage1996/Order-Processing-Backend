using Inventory.Application.Abstractions.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace Inventory.Infrastructure.Persistence;

public sealed class InventoryDatabaseRetryPolicy
{
    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromMilliseconds(100),
        TimeSpan.FromMilliseconds(300)
    ];

    private readonly ILogger<InventoryDatabaseRetryPolicy> _logger;

    public InventoryDatabaseRetryPolicy(
        ILogger<InventoryDatabaseRetryPolicy> logger)
    {
        _logger = logger;
    }

    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await operation(cancellationToken);
            }
            catch (Exception exception)
            {
                var sqliteException = FindSqliteException(exception);

                if (sqliteException is null
                    || !IsDatabaseUnavailable(sqliteException))
                {
                    throw;
                }

                if (IsTemporary(sqliteException)
                    && attempt < RetryDelays.Length)
                {
                    var delay = RetryDelays[attempt];

                    _logger.LogWarning(
                        exception,
                        "The inventory database is busy. Retrying in {DelayMilliseconds} ms.",
                        delay.TotalMilliseconds);

                    await Task.Delay(delay, cancellationToken);
                    continue;
                }

                throw new DatabaseUnavailableException(
                    "The inventory database is unavailable.",
                    exception);
            }
        }
    }

    private static SqliteException? FindSqliteException(Exception exception)
    {
        Exception? current = exception;

        while (current is not null)
        {
            if (current is SqliteException sqliteException)
            {
                return sqliteException;
            }

            current = current.InnerException;
        }

        return null;
    }

    private static bool IsTemporary(SqliteException exception)
    {
        return exception.SqliteErrorCode is 5 or 6;
    }

    private static bool IsDatabaseUnavailable(SqliteException exception)
    {
        return exception.SqliteErrorCode is 5 or 6 or 8 or 10 or 14 or 15;
    }
}
