using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data;
using Scrutineer.Web.Data.Records;
using Scrutineer.Web.Features.Cars;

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
        Options = new DbContextOptionsBuilder<ScrutineerDbContext>().UseSqlite(_connection).AddInterceptors(new YieldingCommandInterceptor()).Options;

        using var ctx = NewContext();
        ctx.Database.EnsureCreated();
        ctx.Users.AddRange(NewUser(UserA, "a@example.com"), NewUser(UserB, "b@example.com"));
        ctx.SaveChanges();
    }

    public DbContextOptions<ScrutineerDbContext> Options { get; }

    public ScrutineerDbContext NewContext() => new(Options);

    public async Task<int> AddTemplateCarAsync(string ownerId, string name = "Elise")
    {
        await using var ctx = NewContext();
        var car = new CarRecord { OwnerId = ownerId, Name = name, Items = TrackCarTemplate.CreateItems() };
        ctx.Cars.Add(car);
        await ctx.SaveChangesAsync();
        return car.Id;
    }

    /// <summary>Adds a light "Sprint" use type (id <see cref="TestUseTypes.Sprint"/>), for tests of choosing between types.</summary>
    public void AddSprintUseType()
    {
        using var ctx = NewContext();
        ctx.UseTypes.Add(new UseTypeRecord { Id = TestUseTypes.Sprint, Name = "Sprint", PluralName = "Sprints", TrackDayEquivalent = 0.3m, SortOrder = 2 });
        ctx.SaveChanges();
    }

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
