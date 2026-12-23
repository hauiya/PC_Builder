using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.HeThong;

namespace PCManagement.Infrastructure.Persistence.Configurations.HeThong;

public class NguoiDungConfiguration : IEntityTypeConfiguration<NguoiDung>
{
    public void Configure(EntityTypeBuilder<NguoiDung> b)
    {
        b.ToTable("NguoiDung");
        b.HasKey(x => x.MaND);
        b.Property(x => x.MaND).HasMaxLength(20);
        b.Property(x => x.TenDangNhap).HasMaxLength(50).IsRequired();
        b.Property(x => x.MatKhauHash).HasMaxLength(64).IsUnicode(false).IsFixedLength();
        b.Property(x => x.Salt).HasMaxLength(32).IsUnicode(false).IsFixedLength();
        b.Property(x => x.HoTen).HasMaxLength(100).IsRequired();
        b.Property(x => x.VaiTro).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.DangHoatDong).HasDefaultValue(true);
        b.HasIndex(x => x.TenDangNhap).IsUnique();
        // CSDL tự chặn Chủ cửa hàng thứ hai, kể cả khi hai máy cùng tạo một lúc
        b.HasIndex(x => x.VaiTro).IsUnique().HasFilter("[VaiTro] = N'ChuCuaHang'").HasDatabaseName("UX_NguoiDung_MotChuCuaHang");
    }
}
