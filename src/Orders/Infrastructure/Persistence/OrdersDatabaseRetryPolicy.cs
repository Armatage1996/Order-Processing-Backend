using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Orders.Application.Abstractions;

namespace Orders.Infrastructure.Persistence;

public sealed class OrdersDatabaseRetryPolicy
{
    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromMilliseconds(100),
        TimeSpan.FromMilliseconds(300)
    ];

    private readonly ILogger<OrdersDatabaseRetryPolicy> _logger;

    public OrdersDatabaseRetryPolicy(ILogger<OrdersDatabaseRetryPolicy> logger)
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

                if (sqliteException is null || !IsUnavailable(sqliteException))
                {
                    throw;
                }

                if (IsTemporary(sqliteException) && attempt < RetryDelays.Length)
                {
                    var delay = RetryDelays[attempt];
                    _logger.LogWarning(
                        exception,
                        "The orders database is busy. Retrying in {DelayMilliseconds} ms.",
                        delay.TotalMilliseconds);
                    await Task.Delay(delay, cancellationToken);
                    continue;
                }

                throw new OrdersDatabaseUnavailableException(
                    "The orders database is unavailable.",
                    exception);
            }
        }
    }

    private static SqliteException? FindSqliteException(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqliteException sqliteException) return sqliteException;
        }

        return null;
    }

    private static bool IsTemporary(SqliteException exception) => exception.SqliteErrorCode is 5 or 6;
    private static bool IsUnavailable(SqliteException exception) => exception.SqliteErrorCode is 5 or 6 or 8 or 10 or 14 or 15;
}
