using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data.Configuration;

public sealed class UseConfiguration : IEntityTypeConfiguration<UseRecord>
{
    public void Configure(EntityTypeBuilder<UseRecord> builder)
    {
        builder.ToTable("Uses");
        builder.Property(u => u.Venue).HasMaxLength(100);
        builder.Property(u => u.Notes).HasMaxLength(1000);
        builder.Property(u => u.Intensity).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(u => new { u.CarId, u.Date });
        builder.HasOne<UseTypeRecord>().WithMany().HasForeignKey(u => u.UseTypeId).OnDelete(DeleteBehavior.Restrict);
    }
}
