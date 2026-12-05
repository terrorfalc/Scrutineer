using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Tests.Infrastructure;

internal sealed class TestDatabase : IDisposable
{
    public const string UserA = "user-a";
    public const string UserB = "user-b";

    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var ctx = NewContext();
        ctx.Database.EnsureCreated();
        ctx.Users.AddRange(NewUser(UserA, "a@example.com"), NewUser(UserB, "b@example.com"));
        ctx.SaveChanges();
    }

    public ScrutineerDbContext NewContext() =>
        new(new DbContextOptionsBuilder<ScrutineerDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();

    private static ApplicationUser NewUser(string id, string email) => new()
    {
        Id = id,
        UserName = email,
        NormalizedUserName = email.ToUpperInvariant(),
        Email = email,
        NormalizedEmail = email.ToUpperInvariant(),
        SecurityStamp = Guid.NewGuid().ToString(),
    };
}
