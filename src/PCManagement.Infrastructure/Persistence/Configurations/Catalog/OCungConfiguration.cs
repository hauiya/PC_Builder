using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class OCungConfiguration : IEntityTypeConfiguration<OCung>
{
    public void Configure(EntityTypeBuilder<OCung> b)
    {
        b.ToTable("OCung");
        b.Property(x => x.GiaoTiep).HasConversion<string>().HasMaxLength(10);
        b.Property(x => x.LoaiOCung).HasConversion<string>().HasMaxLength(10);
    }
}
