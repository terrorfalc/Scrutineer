using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data.Configuration;

public sealed class UseTypeConfiguration : IEntityTypeConfiguration<UseTypeRecord>
{
    public void Configure(EntityTypeBuilder<UseTypeRecord> builder)
    {
        builder.ToTable("UseTypes", t => t.HasCheckConstraint("CK_UseTypes_TrackDayEquivalent", "[TrackDayEquivalent] > 0"));
        builder.Property(t => t.Name).HasMaxLength(30);
        builder.Property(t => t.PluralName).HasMaxLength(30);
        builder.Property(t => t.TrackDayEquivalent).HasPrecision(6, 3);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(t => t.OwnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasData(
            new UseTypeRecord { Id = 1, Name = "Track day", PluralName = "Track days", TrackDayEquivalent = 1.0m, OwnerId = null, SortOrder = 1 },
            new UseTypeRecord { Id = 2, Name = "Sprint", PluralName = "Sprints", TrackDayEquivalent = 0.3m, OwnerId = null, SortOrder = 2 },
            new UseTypeRecord { Id = 3, Name = "Hillclimb", PluralName = "Hillclimbs", TrackDayEquivalent = 0.3m, OwnerId = null, SortOrder = 3 },
            new UseTypeRecord { Id = 4, Name = "Test day", PluralName = "Test days", TrackDayEquivalent = 1.0m, OwnerId = null, SortOrder = 4 });
    }
}
