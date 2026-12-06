using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Scrutineer.Web.Data;

namespace Scrutineer.Web.Tests.Infrastructure;

/// <summary>Hosts the real app over an in-memory SQLite database, a fake clock and header-based sign-in.</summary>
public sealed class ScrutineerAppFactory : WebApplicationFactory<Program>
{
    private readonly TestDatabase _database = new();

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2027, 6, 1, 12, 0, 0, TimeSpan.Zero));

    public ScrutineerDbContext NewContext() => _database.NewContext();

    public Task<int> AddTemplateCarAsync(string ownerId, string name = "Elise")
        => _database.AddTemplateCarAsync(ownerId, name);

    public void AddSprintUseType() => _database.AddSprintUseType();

    public HttpClient CreateClientFor(string? userId)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        if (userId is not null)
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, userId);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Program.cs insists on a connection string; the SQLite options below replace what it builds from this.
        builder.UseSetting("ConnectionStrings:Scrutineer", "Server=placeholder;Database=placeholder");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ScrutineerDbContext>>();
            services.AddSingleton(_database.Options);

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);

            services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, null);
            services.Configure<AuthenticationOptions>(o => o.DefaultAuthenticateScheme = TestAuthHandler.SchemeName);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _database.Dispose();
    }
}
