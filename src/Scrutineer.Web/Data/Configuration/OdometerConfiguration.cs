using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Scrutineer.Web.Data.Records;

namespace Scrutineer.Web.Data.Configuration;

public sealed class OdometerConfiguration : IEntityTypeConfiguration<OdometerRecord>
{
    public void Configure(EntityTypeBuilder<OdometerRecord> builder)
    {
        builder.ToTable("Readings");
        builder.HasIndex(r => new { r.CarId, r.Date });
    }
}
