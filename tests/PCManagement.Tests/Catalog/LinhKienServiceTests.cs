using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Catalog.Services;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Infrastructure.Repositories.Catalog;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Catalog;

/// <summary>Kiểm thử service Danh mục cùng repository thật trên CSDL InMemory đã seed dữ liệu mẫu.</summary>
public class LinhKienServiceTests
{
    private sealed class AnhGia : IImageStorage
    {
        public string ThuMucAnh => "";
        public Task<string> LuuAnhAsync(string duongDanNguon, CancellationToken ct = default) => Task.FromResult("anh.png");
        public string? LayDuongDanDayDu(string? tenFile) => null;
    }

    private sealed class NguoiDungGia : INguoiDungHienTai
    {
        public string MaND => "ND001";
        public string HoTen => "Test";
        public bool LaChuCuaHang => true;
    }

    private static async Task<(LinhKienService Service, InMemoryDbFactory Db)> TaoAsync()
    {
        var f = new InMemoryDbFactory();
        await using (var db = f.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var service = new LinhKienService(
            new LinhKienRepository(f), new Repository<NhomLinhKien>(f), new Repository<Hang>(f), new AnhGia(), new NguoiDungGia());
        return (service, f);
    }

    [Fact]
    public async Task TimKiem_TheoSocketAM5_ChiTraVeLinhKienHoTroAM5()
    {
        var (sv, db) = await TaoAsync();

        var kq = await sv.TimKiemAsync(new BoLocLinhKien { MaSocket = "AM5" });

        await using var ctx = db.CreateDbContext();
        var cpuAm5 = await ctx.CPUs.CountAsync(c => c.MaSocket == "AM5");
        Assert.Equal(cpuAm5, kq.Count(l => l.MaNhom == MaNhomLinhKien.CPU));
        Assert.Contains(kq, l => l.MaNhom == MaNhomLinhKien.Mainboard);
        Assert.Contains(kq, l => l.MaNhom == MaNhomLinhKien.TanNhiet);
        Assert.DoesNotContain(kq, l => l.TenLK.Contains("NH-L9i"));       // tản chỉ hỗ trợ Intel
        Assert.DoesNotContain(kq, l => l.MaNhom == MaNhomLinhKien.RAM);
    }

    [Fact]
    public async Task TimKiem_TheoTuKhoaVaKhoangGia_LocDung()
    {
        var (sv, _) = await TaoAsync();

        var kq = await sv.TimKiemAsync(new BoLocLinhKien { TuKhoa = "Ryzen", GiaDen = 5_000_000 });

        Assert.NotEmpty(kq);
        Assert.All(kq, l => Assert.True(l.TenLK.Contains("Ryzen") && l.GiaBan <= 5_000_000));
    }

    [Fact]
    public async Task TimKiem_TheoDungLuong32GB_ChiRAMVaOCung32GB()
    {
        var (sv, _) = await TaoAsync();

        var kq = await sv.TimKiemAsync(new BoLocLinhKien { MaNhom = MaNhomLinhKien.RAM, DungLuongGB = 32 });

        Assert.NotEmpty(kq);
        Assert.All(kq, l => Assert.Contains("32GB", l.TenLK));
    }

    [Fact]
    public async Task An_LinhKienBiAn_KhongHienKhiTimMacDinh_NhungHienKhiBatHienDaAn()
    {
        var (sv, _) = await TaoAsync();

        await sv.AnAsync("CPU001");

        Assert.DoesNotContain(await sv.TimKiemAsync(new BoLocLinhKien()), l => l.MaLK == "CPU001");
        Assert.Contains(await sv.TimKiemAsync(new BoLocLinhKien { BaoGomDaAn = true }), l => l.MaLK == "CPU001" && l.DaAn);
        Assert.DoesNotContain(await sv.LayUngVienAsync(MaNhomLinhKien.CPU, decimal.MaxValue), l => l.MaLK == "CPU001");
    }

    [Fact]
    public async Task Them_SinhMaTiepTheoTheoNhom()
    {
        var (sv, _) = await TaoAsync();
        var dto = await sv.LayChiTietAsync("CPU001");
        dto!.TenLK = "Intel Core i3-14100F";

        var ma = await sv.ThemAsync(dto);

        Assert.Equal("CPU013", ma);
        Assert.Equal("Intel Core i3-14100F", (await sv.LayChiTietAsync(ma))!.TenLK);
    }

    [Fact]
    public async Task Them_PartNumberTrung_BaoLoi()
    {
        var (sv, _) = await TaoAsync();
        var a = (await sv.LayChiTietAsync("RAM001"))!;
        a.PartNumber = "KF432C16BB/8";
        await sv.SuaAsync(a);

        var b = (await sv.LayChiTietAsync("RAM002"))!;
        b.PartNumber = "KF432C16BB/8";

        await Assert.ThrowsAsync<ValidationException>(() => sv.ThemAsync(b));
        await Assert.ThrowsAsync<ValidationException>(() => sv.SuaAsync(b));
    }

    [Fact]
    public async Task Them_ThieuTenHoacHang_BaoLoi()
    {
        var (sv, _) = await TaoAsync();
        var dto = (await sv.LayChiTietAsync("VGA001"))!;

        dto.TenLK = "  ";
        await Assert.ThrowsAsync<ValidationException>(() => sv.ThemAsync(dto));

        dto.TenLK = "VGA mới";
        dto.MaHang = "KHONGCO";
        await Assert.ThrowsAsync<ValidationException>(() => sv.ThemAsync(dto));
    }

    [Fact]
    public async Task Sua_DoiGiaBanVaGiaNhap_GhiHaiDongLichSuGia()
    {
        var (sv, _) = await TaoAsync();
        var dto = (await sv.LayChiTietAsync("CPU001"))!;
        var giaCu = dto.GiaBan;
        dto.GiaBan = giaCu + 100_000;
        dto.GiaNhap += 50_000;

        await sv.SuaAsync(dto);

        var lichSu = await sv.LayLichSuGiaAsync("CPU001");
        Assert.Equal(2, lichSu.Count);
        var giaBan = Assert.Single(lichSu, l => l.LoaiGia == "Giá bán");
        Assert.Equal(giaCu, giaBan.GiaCu);
        Assert.Equal(100_000, giaBan.ChenhLech);
        Assert.Equal("Sửa tay", giaBan.Nguon);
    }

    [Fact]
    public async Task Sua_KhongDoiGia_KhongGhiLichSu()
    {
        var (sv, _) = await TaoAsync();
        var dto = (await sv.LayChiTietAsync("CPU001"))!;
        dto.TenLK += " (Box)";

        await sv.SuaAsync(dto);

        Assert.Empty(await sv.LayLichSuGiaAsync("CPU001"));
        Assert.EndsWith("(Box)", (await sv.LayChiTietAsync("CPU001"))!.TenLK);
    }

    [Fact]
    public async Task Sua_DoiNhom_BaoLoi()
    {
        var (sv, _) = await TaoAsync();
        var dto = (await sv.LayChiTietAsync("CPU001"))!;
        dto.MaNhom = MaNhomLinhKien.VGA;

        await Assert.ThrowsAsync<ValidationException>(() => sv.SuaAsync(dto));
    }

    [Fact]
    public async Task Sua_TanNhietDoiSocket_CapNhatBangNoi()
    {
        var (sv, db) = await TaoAsync();
        var dto = (await sv.LayChiTietAsync("TAN005"))!;     // Noctua NH-L9i: LGA1700, LGA1851
        dto.ThongSo["Sockets"] = "LGA1851,AM5";

        await sv.SuaAsync(dto);

        await using var ctx = db.CreateDbContext();
        var sockets = await ctx.TanNhietSockets.Where(t => t.MaLK == "TAN005").Select(t => t.MaSocket).OrderBy(s => s).ToListAsync();
        Assert.Equal(["AM5", "LGA1851"], sockets);
    }

    [Fact]
    public async Task NhanBan_TaoMaMoi_GiuThongSo_BoPartNumberVaTonKho()
    {
        var (sv, _) = await TaoAsync();
        var goc = (await sv.LayChiTietAsync("VGA004"))!;
        goc.PartNumber = "GV-N4060WF2OC-8GD";
        await sv.SuaAsync(goc);

        var maMoi = await sv.NhanBanAsync("VGA004");
        var banSao = (await sv.LayChiTietAsync(maMoi))!;

        Assert.NotEqual("VGA004", maMoi);
        Assert.StartsWith("VGA", maMoi);
        Assert.EndsWith("(bản sao)", banSao.TenLK);
        Assert.Null(banSao.PartNumber);
        Assert.Equal(0, banSao.SoLuongTon);
        Assert.Equal(goc.ThongSo, banSao.ThongSo);
    }

    [Fact]
    public async Task LayChiTiet_MaKhongTonTai_TraVeNull()
    {
        var (sv, _) = await TaoAsync();
        Assert.Null(await sv.LayChiTietAsync("KHONGCO"));
        await Assert.ThrowsAsync<NotFoundException>(() => sv.AnAsync("KHONGCO"));
    }
}
