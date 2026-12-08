using System.IO.Compression;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.Backup;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Settings;

public sealed class SaoLuuServiceTests : IDisposable
{
    private readonly string _goc = Path.Combine(Path.GetTempPath(), "pcm-saoluu-" + Guid.NewGuid().ToString("N"));

    private sealed class AnhTam(string thuMuc) : IImageStorage
    {
        public string ThuMucAnh => thuMuc;
        public Task<string> LuuAnhAsync(string duongDanNguon, CancellationToken ct = default) => Task.FromResult("");
        public string? LayDuongDanDayDu(string? tenFile) => null;
    }

    public void Dispose()
    {
        if (Directory.Exists(_goc)) Directory.Delete(_goc, recursive: true);
    }

    private async Task<(SaoLuuService Sv, InMemoryDbFactory Db, string ThuMucAnh)> TaoAsync()
    {
        var f = new InMemoryDbFactory();
        await using (var db = f.CreateDbContext())
        {
            await DataSeeder.SeedAsync(db);
            db.KhachHangs.Add(new KhachHang { MaKH = "KH0001", HoTen = "Nguyễn Văn An", SoDienThoai = "0901234567" });
            db.BaoGias.Add(new BaoGia
            {
                MaBG = "BG20261208001", SoBaoGia = "BG-20261208-001", MaKH = "KH0001", MaND = "ND001", NgayBaoGia = DateTime.Now,
                HieuLucDen = DateTime.Today.AddDays(7), TongTien = 4_389_000, ThueVAT = 10, TrangThai = TrangThaiBaoGia.DaGui,
                ChiTietBaoGias = [new ChiTietBaoGia { MaLK = "CPU009", TenLKLuuLai = "AMD Ryzen 5 7500F", DonGia = 3_990_000, SoLuong = 1 }],
            });
            await db.SaveChangesAsync();
        }
        var anh = Path.Combine(_goc, "Images");
        Directory.CreateDirectory(anh);
        await File.WriteAllTextAsync(Path.Combine(anh, "logo.png"), "anh-gia");
        return (new SaoLuuService(f, new AnhTam(anh), Path.Combine(_goc, "TuDong")), f, anh);
    }

    [Fact]
    public async Task SaoLuu_TaoFileZipCoDuLieuVaAnh_GhiThoiDiem()
    {
        var (sv, db, _) = await TaoAsync();

        var kq = await sv.SaoLuuAsync(Path.Combine(_goc, "USB"));

        Assert.True(File.Exists(kq.DuongDan));
        Assert.StartsWith("PCManagement_SaoLuu_", Path.GetFileName(kq.DuongDan));
        Assert.Equal(1, kq.SoAnh);
        using (var zip = ZipFile.OpenRead(kq.DuongDan))
        {
            Assert.NotNull(zip.GetEntry("dulieu.json"));
            Assert.NotNull(zip.GetEntry("thongtin.json"));
            Assert.NotNull(zip.GetEntry("Images/logo.png"));
        }
        await using var ctx = db.CreateDbContext();
        Assert.NotNull(await ctx.CaiDats.SingleOrDefaultAsync(c => c.Khoa == KhoaCaiDat.LanSaoLuuCuoi));
    }

    [Fact]
    public async Task SaoLuuRoiKhoiPhuc_DuLieuVeDungNhuLucSaoLuu()
    {
        var (sv, db, anh) = await TaoAsync();
        int soLinhKien, soLichSu;
        await using (var ctx = db.CreateDbContext())
        {
            soLinhKien = await ctx.LinhKiens.CountAsync();
            soLichSu = await ctx.LichSuGias.CountAsync();
        }
        var kq = await sv.SaoLuuAsync(Path.Combine(_goc, "USB"));

        // Làm hỏng dữ liệu sau khi sao lưu
        await using (var ctx = db.CreateDbContext())
        {
            ctx.LinhKiens.RemoveRange(await ctx.LinhKiens.Where(l => l.MaNhom == MaNhomLinhKien.VGA).ToListAsync());
            (await ctx.CPUs.SingleAsync(c => c.MaLK == "CPU009")).GiaBan = 1;
            ctx.ChiTietBaoGias.RemoveRange(ctx.ChiTietBaoGias);
            ctx.BaoGias.RemoveRange(ctx.BaoGias);
            (await ctx.CaiDats.SingleAsync(c => c.Khoa == KhoaCaiDat.TenCuaHang)).GiaTri = "Tên sai";
            await ctx.SaveChangesAsync();
        }
        File.Delete(Path.Combine(anh, "logo.png"));

        var kp = await sv.KhoiPhucAsync(kq.DuongDan);

        await using var kt = db.CreateDbContext();
        Assert.Equal(soLinhKien, await kt.LinhKiens.CountAsync());
        Assert.Equal(soLichSu, await kt.LichSuGias.CountAsync());
        var cpu = await kt.CPUs.SingleAsync(c => c.MaLK == "CPU009");                 // giữ đúng lớp con + thông số
        Assert.Equal(3_990_000m, cpu.GiaBan);
        Assert.Equal("AM5", cpu.MaSocket);
        Assert.Equal(11, await kt.VGAs.CountAsync());
        Assert.Equal(4, await kt.TanNhietSockets.CountAsync(t => t.MaLK == "TAN001"));
        var bg = await kt.BaoGias.Include(b => b.ChiTietBaoGias).SingleAsync();
        Assert.Single(bg.ChiTietBaoGias);
        Assert.Equal(TrangThaiBaoGia.DaGui, bg.TrangThai);
        Assert.Equal("Cửa hàng linh kiện PC", (await kt.CaiDats.SingleAsync(c => c.Khoa == KhoaCaiDat.TenCuaHang)).GiaTri);
        Assert.True(File.Exists(Path.Combine(anh, "logo.png")));
        Assert.Equal(1, kp.SoAnh);
        // Đã tự sao lưu dữ liệu trước khi khôi phục
        Assert.Single(Directory.GetFiles(Path.Combine(_goc, "TuDong"), "*.zip"));
    }

    [Fact]
    public async Task KhoiPhuc_FileKhongPhaiBanSaoLuu_BaoLoi_KhongDungDuLieu()
    {
        var (sv, db, _) = await TaoAsync();
        var file = Path.Combine(_goc, "rac.zip");
        await File.WriteAllTextAsync(file, "không phải zip");

        await Assert.ThrowsAsync<ValidationException>(() => sv.KhoiPhucAsync(file));

        await using var kt = db.CreateDbContext();
        Assert.Equal(DuLieuMauLinhKien.TaoDanhSach().Count, await kt.LinhKiens.CountAsync());
    }

    [Fact]
    public async Task KhoiPhuc_DuongDanAnhVuotThuMuc_BaoLoi_KhongDungDuLieu()
    {
        var (sv, db, _) = await TaoAsync();
        var file = Path.Combine(_goc, "duong-dan-khong-hop-le.zip");
        using (var zip = ZipFile.Open(file, ZipArchiveMode.Create))
        {
            await using (var thongTin = zip.CreateEntry("thongtin.json").Open())
                await JsonSerializer.SerializeAsync(thongTin, new { PhienBan = 1, TaoLuc = DateTimeOffset.UtcNow });
            await using (var duLieu = zip.CreateEntry("dulieu.json").Open())
                await JsonSerializer.SerializeAsync(duLieu, new { PhienBan = 1, BanGhi = Array.Empty<object>() });
            zip.CreateEntry("Images/../outside.txt");
        }

        await Assert.ThrowsAsync<ValidationException>(() => sv.KhoiPhucAsync(file));

        await using var kt = db.CreateDbContext();
        Assert.Equal(DuLieuMauLinhKien.TaoDanhSach().Count, await kt.LinhKiens.CountAsync());
        Assert.False(Directory.Exists(Path.Combine(_goc, "TuDong")));
    }
}
