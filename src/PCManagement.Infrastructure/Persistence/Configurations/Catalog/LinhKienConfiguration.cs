using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

/// <summary>Bảng cha của kế thừa TPT: LinhKien → CPU, Mainboard, RAM, VGA, OCung, PSU, CaseMayTinh, TanNhiet.</summary>
public class LinhKienConfiguration : IEntityTypeConfiguration<LinhKien>
{
    public void Configure(EntityTypeBuilder<LinhKien> b)
    {
        b.ToTable("LinhKien", t =>
        {
            t.HasCheckConstraint("CK_LinhKien_GiaBan", "[GiaBan] >= 0");
            t.HasCheckConstraint("CK_LinhKien_GiaNhap", "[GiaNhap] >= 0");
        });
        b.UseTptMappingStrategy();
        b.HasKey(x => x.MaLK);
        b.Property(x => x.MaLK).HasMaxLength(20);
        b.Property(x => x.MaNhom).HasMaxLength(20).IsRequired();
        b.Property(x => x.MaHang).HasMaxLength(20).IsRequired();
        b.Property(x => x.PartNumber).HasMaxLength(50);
        b.Property(x => x.TenLK).HasMaxLength(200).IsRequired();
        b.Property(x => x.Anh).HasMaxLength(260);
        b.Property(x => x.BaoHanhThang).HasDefaultValue(36).HasSentinel(36);   // không có HasSentinel thì EF lưu bảo hành 0 tháng thành 36
        b.Property(x => x.NgayCapNhatGia).HasDefaultValueSql("SYSDATETIME()");
        b.Property(x => x.NgayTao).HasDefaultValueSql("SYSDATETIME()");
        b.Property(x => x.PhienBan).IsConcurrencyToken();
        b.Ignore(x => x.ConHang);

        b.HasOne(x => x.NhomLinhKien).WithMany(n => n.LinhKiens).HasForeignKey(x => x.MaNhom).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Hang).WithMany(h => h.LinhKiens).HasForeignKey(x => x.MaHang).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.MaNhom, x.DaAn }).IncludeProperties(x => new { x.GiaBan, x.TenLK });
        b.HasIndex(x => x.TenLK);
        b.HasIndex(x => x.PartNumber).IsUnique().HasFilter("[PartNumber] IS NOT NULL");
    }
}
