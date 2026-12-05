using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data.Configuration;

public sealed class CarConfiguration : IEntityTypeConfiguration<CarRecord>
{
    public void Configure(EntityTypeBuilder<CarRecord> builder)
    {
        builder.ToTable("Cars");
        builder.Property(c => c.Name).HasMaxLength(60);
        builder.Property(c => c.Registration).HasMaxLength(8);
        builder.Property(c => c.Make).HasMaxLength(40);
        builder.Property(c => c.Model).HasMaxLength(40);
        builder.HasIndex(c => c.OwnerId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.OwnerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(c => c.Uses).WithOne().HasForeignKey(u => u.CarId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(c => c.Readings).WithOne().HasForeignKey(r => r.CarId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(c => c.Items).WithOne().HasForeignKey(i => i.CarId).OnDelete(DeleteBehavior.Cascade);
    }
}
