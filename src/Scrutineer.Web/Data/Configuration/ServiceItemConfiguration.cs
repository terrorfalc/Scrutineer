using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data.Configuration;

public sealed class ServiceItemConfiguration : IEntityTypeConfiguration<ServiceItemRecord>
{
    public void Configure(EntityTypeBuilder<ServiceItemRecord> builder)
    {
        builder.ToTable("Items");
        builder.Property(i => i.Name).HasMaxLength(80);
        builder.Property(i => i.Kind).HasConversion<string>().HasMaxLength(30);
        builder.HasMany(i => i.Limits).WithOne().HasForeignKey(l => l.ServiceItemId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(i => i.Entries).WithOne().HasForeignKey(e => e.ServiceItemId).OnDelete(DeleteBehavior.Cascade);
    }
}
