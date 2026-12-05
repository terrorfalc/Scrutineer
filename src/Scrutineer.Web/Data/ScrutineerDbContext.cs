using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data;

public class ScrutineerDbContext(DbContextOptions<ScrutineerDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<CarRecord> Cars => Set<CarRecord>();
    public DbSet<UseTypeRecord> UseTypes => Set<UseTypeRecord>();
    public DbSet<UseRecord> Uses => Set<UseRecord>();
    public DbSet<OdometerRecord> Readings => Set<OdometerRecord>();
    public DbSet<ServiceItemRecord> Items => Set<ServiceItemRecord>();
    public DbSet<LimitRecord> Limits => Set<LimitRecord>();
    public DbSet<WearLifeRecord> WearLives => Set<WearLifeRecord>();
    public DbSet<LogEntryRecord> Entries => Set<LogEntryRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ScrutineerDbContext).Assembly);
    }
}
