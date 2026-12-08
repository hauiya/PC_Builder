using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Quotation;

namespace PCManagement.Infrastructure.Persistence.Configurations.Quotation;

public class KhachHangConfiguration : IEntityTypeConfiguration<KhachHang>
{
    public void Configure(EntityTypeBuilder<KhachHang> b)
    {
        b.ToTable("KhachHang");
        b.HasKey(x => x.MaKH);
        b.Property(x => x.MaKH).HasMaxLength(20);
        b.Property(x => x.HoTen).HasMaxLength(100).IsRequired();
        b.Property(x => x.SoDienThoai).HasMaxLength(15).IsUnicode(false);
        b.Property(x => x.Email).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.DiaChi).HasMaxLength(300);
        b.HasIndex(x => x.SoDienThoai);
    }
}
