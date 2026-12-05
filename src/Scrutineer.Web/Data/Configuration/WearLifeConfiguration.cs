using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data.Configuration;

public sealed class WearLifeConfiguration : IEntityTypeConfiguration<WearLifeRecord>
{
    public void Configure(EntityTypeBuilder<WearLifeRecord> builder)
    {
        builder.ToTable("WearLives", t => t.HasCheckConstraint("CK_WearLives_Life", "[Life] > 0"));
        builder.Property(w => w.Life).HasPrecision(8, 3);
        builder.HasOne<UseTypeRecord>().WithMany().HasForeignKey(w => w.UseTypeId).OnDelete(DeleteBehavior.Restrict);
    }
}
