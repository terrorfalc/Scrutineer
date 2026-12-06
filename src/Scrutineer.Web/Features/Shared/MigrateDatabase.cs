using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Features.Shared;

/// <summary>
/// Brings the database schema up to date at startup when <c>Scrutineer:Database:MigrateOnStartup</c> is true (set in Azure).
/// Runs inside the retry strategy, so a serverless database that is waking up is retried rather than failing the start.
/// </summary>
public static class MigrateDatabase
{
    public const string SettingKey = "Scrutineer:Database:MigrateOnStartup";

    public static async Task Execute(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ScrutineerDbContext>();
        await db.Database.CreateExecutionStrategy().ExecuteAsync(ct, async token => await db.Database.MigrateAsync(token));
    }
}
