using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Infrastructure.Persistence.Configurations.Recommendation;

public class HoSoNhuCauConfiguration : IEntityTypeConfiguration<HoSoNhuCau>
{
    public void Configure(EntityTypeBuilder<HoSoNhuCau> b)
    {
        b.ToTable("HoSoNhuCau");
        b.HasKey(x => x.MaHoSo);
        b.Property(x => x.MaHoSo).HasMaxLength(20);
        b.Property(x => x.TenHoSo).HasMaxLength(100).IsRequired();
        b.Property(x => x.MoTa).HasMaxLength(500);
        b.Property(x => x.DangDung).HasDefaultValue(true);
    }
}
