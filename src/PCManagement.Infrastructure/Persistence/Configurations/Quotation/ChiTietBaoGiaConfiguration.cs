using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Quotation;

namespace PCManagement.Infrastructure.Persistence.Configurations.Quotation;

/// <summary>Bảng nối n-n BaoGia – LinhKien, có dữ liệu SoLuong, DonGia.</summary>
public class ChiTietBaoGiaConfiguration : IEntityTypeConfiguration<ChiTietBaoGia>
{
    public void Configure(EntityTypeBuilder<ChiTietBaoGia> b)
    {
        b.ToTable("ChiTietBaoGia", t => t.HasCheckConstraint("CK_CTBG_SoLuong", "[SoLuong] > 0"));
        b.HasKey(x => new { x.MaBG, x.MaLK });
        b.Property(x => x.MaBG).HasMaxLength(20);
        b.Property(x => x.MaLK).HasMaxLength(20);
        b.Property(x => x.TenLKLuuLai).HasMaxLength(200).IsRequired();
        b.HasOne(x => x.BaoGia).WithMany(g => g.ChiTietBaoGias).HasForeignKey(x => x.MaBG).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.LinhKien).WithMany().HasForeignKey(x => x.MaLK).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.MaLK);
    }
}
