using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Scrutineer.Web.Tests.Infrastructure;

/// <summary>
/// Forces every async database command to yield for real. SQLite in memory completes synchronously, which hides bugs
/// that only show with SQL Server, where the first await in a page's OnInitializedAsync ends the first render.
/// </summary>
internal sealed class YieldingCommandInterceptor : DbCommandInterceptor
{
    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        await Task.Yield();
        return result;
    }

    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        await Task.Yield();
        return result;
    }

    public override async ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        await Task.Yield();
        return result;
    }
}
