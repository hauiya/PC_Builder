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
        Assert.Equal(VaiTro.QuanLy, phien.VaiTro);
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

    /// <summary>Tạo sẵn Chủ cửa hàng "chu" / "chu12345" và nhân viên "nv01" / "nv123456"; kết thúc với phiên của Chủ cửa hàng.</summary>
    private static async Task<(AuthService Auth, PhienGia Phien, InMemoryDbFactory Db, string MaChu, string MaNV)> TaoCuaHangAsync()
    {
        var (auth, phien, db) = await TaoAsync();
        await auth.DangNhapAsync("admin", "admin123");
        var maChu = await auth.TaoChuCuaHangAsync("chu", "Chủ", "chu12345");
        await auth.DangNhapAsync("chu", "chu12345");
        var maNV = await auth.ThemNguoiDungAsync("nv01", "Trần Bình", "nv123456", VaiTro.NhanVien);
        return (auth, phien, db, maChu, maNV);
    }

    /// <summary>Máy khác cùng nối vào CSDL đó.</summary>
    private static async Task<(AuthService Auth, PhienGia Phien)> MayKhacAsync(InMemoryDbFactory db, string ten, string matKhau)
    {
        var phien = new PhienGia();
        var auth = new AuthService(new Repository<NguoiDung>(db), phien);
        Assert.True(await auth.DangNhapAsync(ten, matKhau));
        return (auth, phien);
    }

    [Fact]
    public async Task KhoaTaiKhoan_NguoiDangDungOMayKhac_PhaiDangXuat()
    {
        var (chu, _, db, _, maNV) = await TaoCuaHangAsync();
        var (nv, _) = await MayKhacAsync(db, "nv01", "nv123456");
        Assert.Null((await nv.KiemTraPhienAsync()).LyDoDangXuat);

        await chu.DatTrangThaiAsync(maNV, false);

        Assert.Contains("bị khóa", (await nv.KiemTraPhienAsync()).LyDoDangXuat);
        Assert.Null((await chu.KiemTraPhienAsync()).LyDoDangXuat);
        nv.DangXuat();
        Assert.False(await nv.DangNhapAsync("nv01", "nv123456"));
        await chu.DatTrangThaiAsync(maNV, true);
        Assert.True(await nv.DangNhapAsync("nv01", "nv123456"));
    }

    [Fact]
    public async Task DoiQuyen_NguoiDangDung_PhaiDangNhapLai_VaMatQuyenNgay()
    {
        var (chu, _, db, _, _) = await TaoCuaHangAsync();
        var (admin, _) = await MayKhacAsync(db, "admin", "admin123");
        await chu.SuaNguoiDungAsync("ND001", "Admin cũ", VaiTro.NhanVien);
        Assert.Contains("Nhân viên", (await admin.KiemTraPhienAsync()).LyDoDangXuat);
        await Assert.ThrowsAsync<BusinessException>(() => admin.LayDanhSachAsync());   // chưa kịp đăng xuất cũng không còn quyền
    }

    [Fact]
    public async Task ChuaDangNhap_KhongBiBaoDangXuat()
    {
        var (auth, _, _) = await TaoAsync();
        Assert.Equal(new(null, 0), await auth.KiemTraPhienAsync());
    }

    [Fact]
    public async Task ChuCuaHang_ChiCoMotNguoi()
    {
        var (auth, phien, _) = await TaoAsync();
        await Assert.ThrowsAsync<BusinessException>(() => auth.TaoChuCuaHangAsync("chu", "Chủ", "chu12345"));   // chưa đăng nhập
        await auth.DangNhapAsync("admin", "admin123");
        Assert.False(await auth.CoChuCuaHangAsync());
        await auth.TaoChuCuaHangAsync("chu", "Chủ", "chu12345");
        await Assert.ThrowsAsync<BusinessException>(() => auth.TaoChuCuaHangAsync("chu2", "Chủ 2", "chu12345"));

        await auth.DangNhapAsync("chu", "chu12345");
        Assert.Equal(VaiTro.ChuCuaHang, phien.VaiTro);
        await Assert.ThrowsAsync<ValidationException>(() => auth.ThemNguoiDungAsync("chu3", "Chủ 3", "chu12345", VaiTro.ChuCuaHang));
        await Assert.ThrowsAsync<ValidationException>(() => auth.SuaNguoiDungAsync("ND001", "Admin", VaiTro.ChuCuaHang));
        Assert.Single(await auth.LayDanhSachAsync(), n => n.VaiTro == VaiTro.ChuCuaHang);
    }

    [Fact]
    public async Task ChuCuaHang_ThemSuaKhoa_NhungKhongTuKhoaMinh_VaKhongMatQuyen()
    {
        var (auth, _, _, maChu, maNV) = await TaoCuaHangAsync();
        Assert.Equal("ND003", maNV);
        await Assert.ThrowsAsync<ValidationException>(() => auth.ThemNguoiDungAsync("NV01 ", "Trùng", "nv123456", VaiTro.NhanVien));
        await Assert.ThrowsAsync<ValidationException>(() => auth.ThemNguoiDungAsync("có dấu", "Sai tên", "nv123456", VaiTro.NhanVien));
        await Assert.ThrowsAsync<ValidationException>(() => auth.DatTrangThaiAsync(maChu, false));

        await auth.SuaNguoiDungAsync(maNV, " Trần Bình An ", VaiTro.QuanLy);
        await auth.SuaNguoiDungAsync(maChu, "Bà chủ", VaiTro.NhanVien);
        var ds = await auth.LayDanhSachAsync();
        Assert.Equal(("Trần Bình An", "Quản lý"), (ds.Single(n => n.MaND == maNV).HoTen, ds.Single(n => n.MaND == maNV).TenVaiTro));
        Assert.Equal(("Bà chủ", VaiTro.ChuCuaHang, true), (ds.Single(n => n.LaToi).HoTen, ds.Single(n => n.LaToi).VaiTro, ds.Single(n => n.LaToi).DangHoatDong));
        await Assert.ThrowsAsync<NotFoundException>(() => auth.DatTrangThaiAsync("ND999", false));
    }

    /// <summary>Cửa hàng mới chỉ có admin: thêm được nhân viên ngay, không phải tạo Chủ cửa hàng trước.</summary>
    [Fact]
    public async Task Admin_ThemDuocNhanVien_KhiChuaCoChuCuaHang()
    {
        var (auth, _, db) = await TaoAsync();
        await auth.DangNhapAsync("admin", "admin123");

        var ma = await auth.ThemNguoiDungAsync("nv01", "Trần Bình", "nv123456", VaiTro.NhanVien);

        var (_, phien) = await MayKhacAsync(db, "nv01", "nv123456");
        Assert.Equal((ma, VaiTro.NhanVien), (phien.MaND, phien.VaiTro));
    }

    /// <summary>Nếu không chặn thì Quản lý tự tạo thêm Quản lý, việc này phải do Chủ cửa hàng quyết định.</summary>
    [Theory]
    [InlineData(VaiTro.QuanLy)]
    [InlineData(VaiTro.ChuCuaHang)]
    public async Task Admin_KhongThemDuocQuyenBangHoacCaoHonMinh(VaiTro vaiTro)
    {
        var (auth, _, _) = await TaoAsync();
        await auth.DangNhapAsync("admin", "admin123");

        await Assert.ThrowsAnyAsync<BusinessException>(() => auth.ThemNguoiDungAsync("ql02", "Quản lý 2", "ql123456", vaiTro));

        Assert.Single(await auth.LayDanhSachAsync());
    }

    [Fact]
    public async Task QuanLy_XemDuocDanhSach_NhungKhongSuaKhoa()
    {
        var (_, _, db, maChu, maNV) = await TaoCuaHangAsync();
        var (ql, _) = await MayKhacAsync(db, "admin", "admin123");
        Assert.Equal([maNV], (await ql.LayDanhSachAsync()).Where(n => n.DuocCapMatKhau).Select(n => n.MaND));
        await Assert.ThrowsAsync<BusinessException>(() => ql.SuaNguoiDungAsync(maNV, "Đổi tên", VaiTro.NhanVien));
        await Assert.ThrowsAsync<BusinessException>(() => ql.DatTrangThaiAsync(maNV, false));
        await Assert.ThrowsAsync<BusinessException>(() => ql.DatLaiMatKhauAsync(maChu, "cuopquyen1"));
        await Assert.ThrowsAsync<BusinessException>(() => ql.YeuCauDuocKhoiPhucAsync());
    }

    [Fact]
    public async Task NhanVien_KhongDuocQuanLyTaiKhoan()
    {
        var (_, _, db, _, _) = await TaoCuaHangAsync();
        var (nv, _) = await MayKhacAsync(db, "nv01", "nv123456");
        await Assert.ThrowsAsync<BusinessException>(() => nv.LayDanhSachAsync());
        await Assert.ThrowsAsync<BusinessException>(() => nv.ThemNguoiDungAsync("nv02", "Bạn", "nv123456", VaiTro.NhanVien));
        await Assert.ThrowsAsync<BusinessException>(() => nv.DatLaiMatKhauAsync("ND001", "cuopquyen1"));
        await Assert.ThrowsAsync<BusinessException>(() => nv.TaoChuCuaHangAsync("chu9", "X", "chu12345"));
    }

    [Fact]
    public async Task KhoiPhuc_QuanLyDuocLamKhiChuaCoChu_SauDoChiChuCuaHang()
    {
        var (auth, _, _) = await TaoAsync();
        await auth.DangNhapAsync("admin", "admin123");
        await auth.YeuCauDuocKhoiPhucAsync();   // máy mới cài: chưa có ai để chiếm quyền
        await auth.TaoChuCuaHangAsync("chu", "Chủ", "chu12345");
        await Assert.ThrowsAsync<BusinessException>(() => auth.YeuCauDuocKhoiPhucAsync());
        await auth.DangNhapAsync("chu", "chu12345");
        await auth.YeuCauDuocKhoiPhucAsync();
    }

    /// <summary>Gỡ cài đặt trên máy chủ xóa luôn dữ liệu cả cửa hàng, nên phải là quyền cao nhất đang có.</summary>
    [Fact]
    public async Task XoaCaCuaHang_ChiChuCuaHang_HoacQuanLyKhiChuaCoChu()
    {
        var (auth, _, _) = await TaoAsync();
        await Assert.ThrowsAsync<BusinessException>(() => auth.YeuCauDuocXoaCuaHangAsync());   // chưa đăng nhập
        await auth.DangNhapAsync("admin", "admin123");
        await auth.YeuCauDuocXoaCuaHangAsync();
        await auth.TaoChuCuaHangAsync("chu", "Chủ", "chu12345");
        Assert.Contains("gỡ cài đặt", (await Assert.ThrowsAsync<BusinessException>(() => auth.YeuCauDuocXoaCuaHangAsync())).Message);
        await auth.DangNhapAsync("chu", "chu12345");
        await auth.YeuCauDuocXoaCuaHangAsync();
    }

    [Fact]
    public async Task QuenMatKhau_BaoChoQuanLy_CapMatKhauMoi_ThiHetCho()
    {
        var (chu, _, db, _, maNV) = await TaoCuaHangAsync();
        var (ql, _) = await MayKhacAsync(db, "admin", "admin123");
        var dangNhap = new AuthService(new Repository<NguoiDung>(db), new PhienGia());
        await dangNhap.YeuCauCapLaiMatKhauAsync(" NV01 ");
        Assert.Equal((1, 1), ((await ql.KiemTraPhienAsync()).SoYeuCauMatKhau, (await chu.KiemTraPhienAsync()).SoYeuCauMatKhau));
        Assert.True((await ql.LayDanhSachAsync()).Single(n => n.MaND == maNV).DangChoMatKhau);

        await ql.DatLaiMatKhauAsync(maNV, "tam7890x");

        Assert.Equal(0, (await ql.KiemTraPhienAsync()).SoYeuCauMatKhau);
        Assert.False(await dangNhap.DangNhapAsync("nv01", "nv123456"));
        Assert.True(await dangNhap.DangNhapAsync("nv01", "tam7890x"));
    }

    [Fact]
    public async Task QuenMatKhau_CuaQuanLy_ChiChuCuaHangThay_VaTuDangNhapDuocThiHetCho()
    {
        var (chu, _, db, _, _) = await TaoCuaHangAsync();
        var (ql, _) = await MayKhacAsync(db, "admin", "admin123");
        await ql.YeuCauCapLaiMatKhauAsync("admin");
        Assert.Equal((0, 1), ((await ql.KiemTraPhienAsync()).SoYeuCauMatKhau, (await chu.KiemTraPhienAsync()).SoYeuCauMatKhau));
        Assert.True(await ql.DangNhapAsync("admin", "admin123"));
        Assert.Equal(0, (await chu.KiemTraPhienAsync()).SoYeuCauMatKhau);
    }

    [Theory]
    [InlineData("khongco")]
    [InlineData("chu")]    // không ai cấp lại được mật khẩu của Chủ cửa hàng
    [InlineData("nvkhoa")]
    public async Task QuenMatKhau_TaiKhoanKhongCapLaiDuoc_KhongBaoGi_KhongLoRaTenNaoCoThat(string ten)
    {
        var (chu, _, _, _, _) = await TaoCuaHangAsync();
        await chu.DatTrangThaiAsync(await chu.ThemNguoiDungAsync("nvkhoa", "Đã nghỉ", "nv123456", VaiTro.NhanVien), false);
        await chu.YeuCauCapLaiMatKhauAsync(ten);
        Assert.Equal(0, (await chu.KiemTraPhienAsync()).SoYeuCauMatKhau);
        await Assert.ThrowsAsync<ValidationException>(() => chu.YeuCauCapLaiMatKhauAsync("  "));
    }
}
