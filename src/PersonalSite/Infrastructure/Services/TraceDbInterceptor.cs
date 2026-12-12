using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace PersonalSite.Infrastructure.Services;

/// <summary>
/// Records the real duration of each database command on the current request
/// trace. EF Core 10 does not emit ActivitySource spans for SQLite, so this
/// interceptor is the honest source of the "data" layer.
/// </summary>
public sealed class TraceDbInterceptor(RequestTraceStore store) : DbCommandInterceptor
{
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        => result;

    public override DbDataReader ReaderExecuted(
        DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
    {
        store.RecordDatabase(eventData.Duration.TotalMilliseconds);
        return result;
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        store.RecordDatabase(eventData.Duration.TotalMilliseconds);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
        => result;

    public override int NonQueryExecuted(
        DbCommand command, CommandExecutedEventData eventData, int result)
    {
        store.RecordDatabase(eventData.Duration.TotalMilliseconds);
        return result;
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, int result,
        CancellationToken cancellationToken = default)
    {
        store.RecordDatabase(eventData.Duration.TotalMilliseconds);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
        => result;

    public override object? ScalarExecuted(
        DbCommand command, CommandExecutedEventData eventData, object? result)
    {
        store.RecordDatabase(eventData.Duration.TotalMilliseconds);
        return result;
    }

    public override ValueTask<object?> ScalarExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, object? result,
        CancellationToken cancellationToken = default)
    {
        store.RecordDatabase(eventData.Duration.TotalMilliseconds);
        return ValueTask.FromResult(result);
    }
}
