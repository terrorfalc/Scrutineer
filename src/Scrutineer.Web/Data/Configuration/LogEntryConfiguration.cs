using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data.Configuration;

public sealed class LogEntryConfiguration : IEntityTypeConfiguration<LogEntryRecord>
{
    public void Configure(EntityTypeBuilder<LogEntryRecord> builder)
    {
        builder.ToTable("Entries");
        builder.Property(e => e.Outcome).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Notes).HasMaxLength(1000);
        builder.Property(e => e.PartUsed).HasMaxLength(100);
        builder.HasIndex(e => new { e.ServiceItemId, e.Date });
    }
}
