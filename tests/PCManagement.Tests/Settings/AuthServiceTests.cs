using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Common;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Services;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Tests.TestData;


namespace PCManagement.Tests.Settings;

public class AuthServiceTests
{
    private static async Task<(AuthService Auth, PhienGia Phien, InMemoryDbFactory Db)> TaoAsync()
    {
        var f = new InMemoryDbFactory();
        await using (var db = f.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var phien = new PhienGia();
        return (new AuthService(new Repository<NguoiDung>(f), phien), phien, f);
    }

    [Fact]
    public void MatKhau_BamCoSalt_DungDoDaiCot()
    {
        var salt = MatKhau.TaoSalt();
        var hash = MatKhau.Bam("bimat123", salt);

        Assert.Equal(32, salt.Length);
        Assert.Equal(64, hash.Length);
        Assert.Equal(hash, MatKhau.Bam("bimat123", salt));
        Assert.NotEqual(hash, MatKhau.Bam("bimat123", MatKhau.TaoSalt()));
        Assert.True(MatKhau.KhopMatKhau("bimat123", salt, hash, out var cu) && !cu);
        Assert.False(MatKhau.KhopMatKhau("bimat124", salt, hash, out _));
    }

    [Fact]
    public async Task DangNhap_AdminMacDinh_ThanhCong_DatPhien()
    {
        var (auth, phien, _) = await TaoAsync();

        Assert.True(await auth.DangNhapAsync("ADMIN ", "admin123"));   // không phân biệt hoa thường, bỏ khoảng trắng
        Assert.True(phien.DaDangNhap);
        Assert.True(phien.LaChuCuaHang);
        Assert.Equal("ND001", phien.MaND);
        Assert.True(await auth.DangDungMatKhauMacDinhAsync());
    }

    [Theory]
    [InlineData("admin", "sai")]
    [InlineData("khongco", "admin123")]
    [InlineData("admin", "")]
    public async Task DangNhap_Sai_TraVeFalse(string ten, string mk)
    {
        var (auth, phien, _) = await TaoAsync();
        Assert.False(await auth.DangNhapAsync(ten, mk));
        Assert.False(phien.DaDangNhap);
    }

    [Fact]
    public async Task DangNhap_HashKieuCu_VanVaoDuoc_VaDuocBamLai()
    {
        var (auth, _, db) = await TaoAsync();
        await using (var ctx = db.CreateDbContext())
        {
            var salt = MatKhau.TaoSalt();
            ctx.NguoiDungs.Add(new NguoiDung { MaND = "ND099", TenDangNhap = "cu", HoTen = "Tài khoản cũ", Salt = salt,
                MatKhauHash = MatKhau.BamKieuCu("matkhaucu", salt), VaiTro = VaiTro.NhanVien });
            await ctx.SaveChangesAsync();
        }

        Assert.True(await auth.DangNhapAsync("cu", "matkhaucu"));

        await using var kt = db.CreateDbContext();
        var nd = await kt.NguoiDungs.SingleAsync(n => n.MaND == "ND099");
        Assert.True(MatKhau.KhopMatKhau("matkhaucu", nd.Salt, nd.MatKhauHash, out var vanKieuCu));
        Assert.False(vanKieuCu);
    }

    [Fact]
    public async Task DoiMatKhau_KiemTraMatKhauCu_DoDai_VaDangNhapLaiDuoc()
    {
        var (auth, _, _) = await TaoAsync();
        await auth.DangNhapAsync("admin", "admin123");

        await Assert.ThrowsAsync<ValidationException>(() => auth.DoiMatKhauAsync("sai", "matkhaumoi"));
        await Assert.ThrowsAsync<ValidationException>(() => auth.DoiMatKhauAsync("admin123", "123"));
        await auth.DoiMatKhauAsync("admin123", "matkhaumoi");

        Assert.False(await auth.DangDungMatKhauMacDinhAsync());
        auth.DangXuat();
        Assert.False(await auth.DangNhapAsync("admin", "admin123"));
        Assert.True(await auth.DangNhapAsync("admin", "matkhaumoi"));
    }

    [Fact]
    public async Task QuanLyTaiKhoan_ThemKhoaMoKhoa()
    {
        var (auth, _, _) = await TaoAsync();
        await auth.DangNhapAsync("admin", "admin123");

        var ma = await auth.ThemNguoiDungAsync("Nhanvien1", "Trần Bình", "nv123456", laChuCuaHang: false);
        Assert.Equal("ND002", ma);
        await Assert.ThrowsAsync<ValidationException>(() => auth.ThemNguoiDungAsync("nhanvien1", "Trùng", "nv123456", false));
        await Assert.ThrowsAsync<ValidationException>(() => auth.ThemNguoiDungAsync("có dấu", "Sai tên", "nv123456", false));

        await auth.DatTrangThaiAsync(ma, false);
        Assert.False((await auth.LayDanhSachAsync()).Single(n => n.MaND == ma).DangHoatDong);
        auth.DangXuat();
        Assert.False(await auth.DangNhapAsync("nhanvien1", "nv123456"));   // bị khóa

        await auth.DangNhapAsync("admin", "admin123");
        await auth.DatTrangThaiAsync(ma, true);
        auth.DangXuat();
        Assert.True(await auth.DangNhapAsync("nhanvien1", "nv123456"));
    }

    [Fact]
    public async Task NhanVien_KhongDuocQuanLyTaiKhoan()
    {
        var (auth, phien, _) = await TaoAsync();
        await auth.DangNhapAsync("admin", "admin123");
        await auth.ThemNguoiDungAsync("nv01", "Nhân viên", "nv123456", false);
        auth.DangXuat();
        await auth.DangNhapAsync("nv01", "nv123456");

        Assert.False(phien.LaChuCuaHang);
        await Assert.ThrowsAsync<BusinessException>(() => auth.LayDanhSachAsync());
        await Assert.ThrowsAsync<BusinessException>(() => auth.ThemNguoiDungAsync("nv2", "X", "nv123456", true));
    }

    [Fact]
    public async Task KhongTuKhoaMinh_VaPhaiConMotChuCuaHang()
    {
        var (auth, _, _) = await TaoAsync();
        await auth.DangNhapAsync("admin", "admin123");
        await Assert.ThrowsAsync<ValidationException>(() => auth.DatTrangThaiAsync("ND001", false));

        var chu2 = await auth.ThemNguoiDungAsync("chu2", "Chủ 2", "chu2pass", true);
        auth.DangXuat();
        await auth.DangNhapAsync("chu2", "chu2pass");
        await auth.DatTrangThaiAsync("ND001", false);                                  // còn chu2 → được
        await Assert.ThrowsAsync<ValidationException>(() => auth.DatTrangThaiAsync(chu2, false)); // tự khóa
    }

    [Fact]
    public async Task DatLaiMatKhau_NhanVienDangNhapBangMatKhauMoi()
    {
        var (auth, _, _) = await TaoAsync();
        await auth.DangNhapAsync("admin", "admin123");
        var ma = await auth.ThemNguoiDungAsync("nv01", "Nhân viên", "nv123456", false);

        await auth.DatLaiMatKhauAsync(ma, "tam7890x");
        auth.DangXuat();

        Assert.False(await auth.DangNhapAsync("nv01", "nv123456"));
        Assert.True(await auth.DangNhapAsync("nv01", "tam7890x"));
    }
}
