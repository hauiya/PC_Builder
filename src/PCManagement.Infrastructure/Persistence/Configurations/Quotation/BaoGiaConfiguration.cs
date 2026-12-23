using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Quotation;

namespace PCManagement.Infrastructure.Persistence.Configurations.Quotation;

public class BaoGiaConfiguration : IEntityTypeConfiguration<BaoGia>
{
    public void Configure(EntityTypeBuilder<BaoGia> b)
    {
        b.ToTable("BaoGia");
        b.HasKey(x => x.MaBG);
        b.Property(x => x.MaBG).HasMaxLength(20);
        b.Property(x => x.SoBaoGia).HasMaxLength(15).IsUnicode(false).IsFixedLength();
        b.Property(x => x.MaKH).HasMaxLength(20).IsRequired();
        b.Property(x => x.MaND).HasMaxLength(20).IsRequired();
        b.Property(x => x.MaHoSo).HasMaxLength(20);
        b.Property(x => x.MucCauHinh).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.TrangThai).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.ThueVAT).HasPrecision(5, 2);
        b.Property(x => x.GhiChu).HasMaxLength(500);
        b.Property(x => x.NgayBaoGia).HasDefaultValueSql("SYSDATETIME()");
        b.Property(x => x.BaoHanhDen).HasColumnType("date");
        b.Property(x => x.PhienBan).IsConcurrencyToken();

        b.HasOne(x => x.KhachHang).WithMany(k => k.BaoGias).HasForeignKey(x => x.MaKH).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaND).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.HoSoNhuCau).WithMany().HasForeignKey(x => x.MaHoSo).OnDelete(DeleteBehavior.ClientSetNull);

        b.HasIndex(x => x.SoBaoGia).IsUnique();
        b.HasIndex(x => x.NgayBaoGia);
        b.HasIndex(x => x.MaKH);
    }
}
