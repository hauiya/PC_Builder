using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class NhomLinhKienConfiguration : IEntityTypeConfiguration<NhomLinhKien>
{
    public void Configure(EntityTypeBuilder<NhomLinhKien> b)
    {
        b.ToTable("NhomLinhKien");
        b.HasKey(x => x.MaNhom);
        b.Property(x => x.MaNhom).HasMaxLength(20);
        b.Property(x => x.TenNhom).HasMaxLength(100).IsRequired();
        b.Property(x => x.CoKiemTraTuongThich).HasDefaultValue(true);
    }
}
