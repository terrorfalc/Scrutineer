using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data.Configuration;

public sealed class LimitConfiguration : IEntityTypeConfiguration<LimitRecord>
{
    public void Configure(EntityTypeBuilder<LimitRecord> builder)
    {
        builder.ToTable("Limits", t =>
        {
            t.HasCheckConstraint("CK_Limits_RoadMilesLife", "[RoadMilesLife] IS NULL OR [RoadMilesLife] > 0");
            t.HasCheckConstraint("CK_Limits_Count", "[Count] IS NULL OR [Count] > 0");
            t.HasCheckConstraint("CK_Limits_Amount", "[Amount] IS NULL OR [Amount] > 0");
        });
        builder.HasDiscriminator<string>("LimitKind")
            .HasValue<WearLimitRecord>("Wear")
            .HasValue<OutingsLimitRecord>("Outings")
            .HasValue<TimeLimitRecord>("Time");
        builder.Property("LimitKind").HasMaxLength(20);
    }
}

public sealed class WearLimitConfiguration : IEntityTypeConfiguration<WearLimitRecord>
{
    public void Configure(EntityTypeBuilder<WearLimitRecord> builder)
    {
        builder.HasMany(l => l.Lives).WithOne().HasForeignKey(w => w.WearLimitRecordId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class OutingsLimitConfiguration : IEntityTypeConfiguration<OutingsLimitRecord>
{
    public void Configure(EntityTypeBuilder<OutingsLimitRecord> builder)
    {
        builder.Property(l => l.Count).HasColumnName("Count");
    }
}

public sealed class TimeLimitConfiguration : IEntityTypeConfiguration<TimeLimitRecord>
{
    public void Configure(EntityTypeBuilder<TimeLimitRecord> builder)
    {
        builder.Property(l => l.Unit).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Amount).HasColumnName("Amount");
    }
}
