using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.Backup;
using PCManagement.Infrastructure.Persistence;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Infrastructure.Repositories.Catalog;
using PCManagement.Infrastructure.Repositories.Quotation;
using PCManagement.Infrastructure.Storage;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Infrastructure;

/// <summary>Hai máy (hai thư mục ảnh, hai repository) cùng dùng một CSDL.</summary>
public class DungChungNhieuMayTests : IDisposable
{
    private readonly string _goc = Path.Combine(Path.GetTempPath(), "NhieuMay_" + Guid.NewGuid().ToString("N"));
    private readonly InMemoryDbFactory _db = new();

    public DungChungNhieuMayTests() => Directory.CreateDirectory(_goc);
    public void Dispose() => Directory.Delete(_goc, true);

    private ImageStorageService May(string ten, bool trongCSDL = true) => new(new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?> { ["App:ImageFolder"] = Path.Combine(_goc, ten), ["App:AnhTrongCSDL"] = trongCSDL ? null : "false" }).Build(), _db);

    private string FileAnh()
    {
        var f = Path.Combine(_goc, Guid.NewGuid().ToString("N") + ".png");
        File.WriteAllBytes(f, [1, 2, 3, 4]);
        return f;
    }

    [Fact]
    public async Task AnhThemOMayNay_HienDuocOMayKhac()
    {
        var ten = await May("A").LuuAnhAsync(FileAnh());
        var o = May("B").LayDuongDanDayDu(ten);
        Assert.StartsWith(Path.Combine(_goc, "B"), o);
        Assert.Equal([1, 2, 3, 4], File.ReadAllBytes(o!));
    }

    [Theory]
    [InlineData("../ngoai.png")]
    [InlineData("..\\ngoai.png")]
    [InlineData("chay.exe")]
    public async Task TenAnhKhongAnToan_KhongGhiRaMay(string ten)
    {
        await using (var db = _db.CreateDbContext())
        {
            db.AnhLuuTrus.Add(new() { TenFile = ten, NoiDung = [1] });
            await db.SaveChangesAsync();
        }
        Assert.Null(May("B").LayDuongDanDayDu(ten));
        Assert.Empty(Directory.GetFiles(_goc, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task BanMotMay_KhongGhiAnhVaoCSDL()
    {
        await May("A", trongCSDL: false).LuuAnhAsync(FileAnh());
        await using var db = _db.CreateDbContext();
        Assert.Empty(db.AnhLuuTrus);
    }

    [Fact]
    public async Task SaoLuu_GomCaAnhMayKhacThem_VaKhoiPhucTraLaiCSDL()
    {
        var ten = await May("A").LuuAnhAsync(FileAnh());
        await using (var db = _db.CreateDbContext())
        {
            await DataSeeder.SeedAsync(db);
            (await db.LinhKiens.FirstAsync(l => l.MaLK == "CPU001")).Anh = ten;
            await db.SaveChangesAsync();
        }

        // Máy B sao lưu khi chưa từng tải ảnh này về, rồi khôi phục
        var sl = new SaoLuuService(_db, May("B"), Path.Combine(_goc, "tudong"));
        var kq = await sl.SaoLuuAsync(Path.Combine(_goc, "saoluu"));
        Assert.Equal(1, kq.SoAnh);
        await using (var db = _db.CreateDbContext())
        {
            db.AnhLuuTrus.RemoveRange(db.AnhLuuTrus);
            await db.SaveChangesAsync();
        }
        await sl.KhoiPhucAsync(kq.DuongDan);

        await using var sau = _db.CreateDbContext();
        Assert.Equal([1, 2, 3, 4], (await sau.AnhLuuTrus.SingleAsync(a => a.TenFile == ten)).NoiDung);
    }

    private static BaoGia BaoGia(string ma = "", int phienBan = 0, string? ghiChu = null) => new()
    {
        MaBG = ma, MaND = "ND001", NgayBaoGia = new DateTime(2026, 12, 22, 9, 0, 0), HieuLucDen = new DateTime(2026, 12, 29),
        PhienBan = phienBan, GhiChu = ghiChu,
        ChiTietBaoGias = [new ChiTietBaoGia { MaLK = "CPU001", TenLKLuuLai = "CPU", SoLuong = 1, DonGia = 1 }],
    };

    [Fact]
    public async Task HaiMayCungSuaMotBaoGia_MayLuuSauBiBaoXungDot()
    {
        await using (var db = _db.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var repo = new BaoGiaRepository(_db);
        var kh = new KhachHang { HoTen = "Khách" };
        var ma = await repo.LuuAsync(BaoGia(), kh);
        await repo.LuuAsync(BaoGia(ma, 0, "máy A"), kh);

        await Assert.ThrowsAsync<XungDotException>(() => repo.LuuAsync(BaoGia(ma, 0, "máy B"), kh));
        var bg = (await repo.LayAsync(ma))!;
        Assert.Equal(("máy A", 1), (bg.GhiChu, bg.PhienBan));
    }

    [Fact]
    public async Task QuanLyDoiTrangThai_NhanVienDangSuaCungBiBaoXungDot()
    {
        await using (var db = _db.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var repo = new BaoGiaRepository(_db);
        var kh = new KhachHang { HoTen = "Khách" };
        var ma = await repo.LuuAsync(BaoGia(), kh);
        await repo.DoiTrangThaiAsync(ma, TrangThaiBaoGia.DaGui);
        await Assert.ThrowsAsync<XungDotException>(() => repo.LuuAsync(BaoGia(ma), kh));
    }

    [Fact]
    public async Task HaiMayCungSuaMotLinhKien_MayLuuSauBiBaoXungDot()
    {
        await using (var db = _db.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var repo = new LinhKienRepository(_db);
        var a = (await repo.LayDayDuAsync("CPU001"))!;
        var b = (await repo.LayDayDuAsync("CPU001"))!;
        a.GiaBan += 1000;
        b.SoLuongTon = 99;
        await repo.CapNhatAsync(a, "ND001");
        await Assert.ThrowsAsync<XungDotException>(() => repo.CapNhatAsync(b, "ND001"));
    }
}
