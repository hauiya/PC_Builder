using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Infrastructure.Persistence.Configurations.Recommendation;

/// <summary>Bảng nối n-n HoSoNhuCau – NhomLinhKien, có dữ liệu TyLe.</summary>
public class PhanBoNganSachConfiguration : IEntityTypeConfiguration<PhanBoNganSach>
{
    public void Configure(EntityTypeBuilder<PhanBoNganSach> b)
    {
        b.ToTable("PhanBoNganSach", t => t.HasCheckConstraint("CK_PhanBo_TyLe", "[TyLe] BETWEEN 0 AND 100"));
        b.HasKey(x => new { x.MaHoSo, x.MaNhom });
        b.Property(x => x.MaHoSo).HasMaxLength(20);
        b.Property(x => x.MaNhom).HasMaxLength(20);
        b.Property(x => x.TyLe).HasPrecision(5, 2);
        b.HasOne(x => x.HoSoNhuCau).WithMany(h => h.PhanBoNganSachs).HasForeignKey(x => x.MaHoSo).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.NhomLinhKien).WithMany().HasForeignKey(x => x.MaNhom).OnDelete(DeleteBehavior.Restrict);
    }
}
