using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Services;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Compatibility;
using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Services;
using PCManagement.Application.Recommendation.Dtos;
using PCManagement.Application.Recommendation.Services;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Recommendation;
using PCManagement.Domain.Enums;
using PCAdvisor.Mau;
using PCManagement.Infrastructure.Persistence;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Infrastructure.Repositories.Catalog;
using PCManagement.Infrastructure.Repositories.Recommendation;
using PCManagement.Tests.TestData;
using Xunit.Abstractions;

namespace PCManagement.Tests.Recommendation;

/// <summary>
/// Tiêu chí nghiệm thu: với dữ liệu mẫu, mọi hồ sơ × nhiều mức ngân sách đều ra cấu hình
/// không lỗi đỏ, ≤ ngân sách, đạt yêu cầu tối thiểu; ngân sách thấp báo đúng số tiền thiếu; chạy &lt; 3 giây.
/// </summary>
public class RecommendationServiceTests(ITestOutputHelper output)
{
    private sealed class AnhGia : IImageStorage
    {
        public string ThuMucAnh => "";
        public Task<string> LuuAnhAsync(string duongDanNguon, CancellationToken ct = default) => Task.FromResult("");
        public string? LayDuongDanDayDu(string? tenFile) => null;
    }

    private sealed class NguoiDungGia : INguoiDungHienTai
    {
        public string MaND => "ND001";
        public string HoTen => "Test";
    }

    private static readonly ICompatibilityEngine Engine =
        new ServiceCollection().AddCompatibilityModule().BuildServiceProvider().GetRequiredService<ICompatibilityEngine>();

    private static async Task<(RecommendationService Rec, HoSoNhuCauService HoSo)> TaoAsync(Func<AppDbContext, Task>? suaKho = null)
    {
        var f = new InMemoryDbFactory();
        await using (var db = f.CreateDbContext())
        {
            await DuLieuMau.NapAsync(db);
            if (suaKho is not null) await suaKho(db);
        }
        var linhKien = new LinhKienService(new LinhKienRepository(f), new Repository<NhomLinhKien>(f), new Repository<Hang>(f),
            new AnhGia(), new NguoiDungGia());
        var hoSo = new HoSoNhuCauService(new HoSoNhuCauRepository(f), new Repository<PhanMem>(f));
        var boiCanh = new BoiCanhKiemTraProvider(new Repository<ChipsetDoiCPU>(f), new Repository<CaiDat>(f), new Repository<HoSoNhuCau>(f));
        return (new RecommendationService(linhKien, hoSo, boiCanh, Engine, new Repository<CaiDat>(f)), hoSo);
    }

    private static YeuCauDeXuat YeuCau(string maHoSo, decimal nganSach, params string[] phanMem)
        => new() { MaHoSo = maHoSo, NganSach = nganSach, DanhSachMaPhanMem = phanMem };

    public static TheoryData<string> CacHoSo => ["VANPHONG", "LAPTRINH", "GAMEAAA", "GAMEFPS", "DOHOA", "DUNGPHIM", "AIRENDER"];

    private static void KiemTraPhuongAn(PhuongAn pa, decimal nganSach, YeuCauCauHinh yc)
    {
        var ch = pa.CauHinh;
        Assert.DoesNotContain(pa.KetQuaKiemTra, k => k.LaLoi());
        Assert.True(pa.TongTien <= nganSach, $"{pa.Muc}: {pa.TongTien:N0} > {nganSach:N0}");
        Assert.NotNull(ch.CPU);
        Assert.NotNull(ch.Mainboard);
        Assert.NotNull(ch.PSU);
        Assert.NotNull(ch.Case);
        Assert.True(ch.RAMs.Sum(r => r.DungLuongGB) >= yc.RAMToiThieuGB, "RAM chưa đủ");
        Assert.True(ch.OCungs.Where(o => o.LoaiOCung == LoaiOCung.SSD).Sum(o => o.DungLuongGB) >= yc.SSDToiThieuGB, "SSD chưa đủ");
        Assert.True(ch.CPU!.DiemHieuNang >= yc.DiemCPUToiThieu, "CPU yếu hơn yêu cầu");
        if (yc.CanVGA) Assert.True(ch.VGA is not null && ch.VGA.DiemHieuNang >= yc.DiemVGAToiThieu, "VGA chưa đạt");
        if (ch.VGA is null) Assert.True(ch.CPU.CoIGPU, "Không VGA nhưng CPU không có iGPU");
        if (!ch.CPU.KemTanNhiet) Assert.NotNull(ch.TanNhiet);
    }

    [Theory]
    [MemberData(nameof(CacHoSo))]
    public async Task MoiHoSo_NhieuMucNganSach_RaCauHinhHopLe(string maHoSo)
    {
        var (rec, hoSoSv) = await TaoAsync();
        var yc = BoTinhYeuCau.Gop((await hoSoSv.LayAsync(maHoSo))!, []);

        // Ngân sách 1đ → biết giá cấu hình rẻ nhất đạt yêu cầu (nằm ở cột Nâng cấp, kèm số tiền thiếu)
        var doGia = await rec.DeXuatAsync(YeuCau(maHoSo, 1));
        Assert.False(doGia.DuNganSach);
        Assert.Null(doGia.KhuyenNghi);
        Assert.NotNull(doGia.NangCap);
        var giaReNhat = doGia.NangCap!.TongTien;
        Assert.Equal(giaReNhat - 1, doGia.SoTienThieu);

        foreach (var heSo in new[] { 1.0m, 1.4m, 2.5m })
        {
            var nganSach = Math.Ceiling(giaReNhat * heSo / 100_000m) * 100_000m;
            var dongHo = Stopwatch.StartNew();
            var kq = await rec.DeXuatAsync(YeuCau(maHoSo, nganSach));
            dongHo.Stop();
            output.WriteLine($"{maHoSo} ngân sách {nganSach:N0}: khuyến nghị {kq.KhuyenNghi?.TongTien:N0} ({kq.KhuyenNghi?.TongDiem} đ), " +
                             $"nâng cấp {kq.NangCap?.TongTien:N0} ({kq.NangCap?.TongDiem} đ, cần thêm {kq.SoTienCanThemNangCap:N0}) – {dongHo.ElapsedMilliseconds} ms");

            Assert.True(dongHo.Elapsed < TimeSpan.FromSeconds(3), $"Đề xuất mất {dongHo.ElapsedMilliseconds} ms");
            Assert.True(kq.DuNganSach);
            KiemTraPhuongAn(kq.KhuyenNghi!, nganSach, yc);
            Assert.True(kq.KhuyenNghi!.TongTien >= giaReNhat);
            if (kq.NangCap is null) continue;   // kho hết linh kiện tốt hơn (ngân sách đã rất cao)

            // Nâng cấp: mạnh hơn hoặc bằng, đắt hơn Khuyến nghị nhưng không quá 30%, khác Khuyến nghị
            KiemTraPhuongAn(kq.NangCap, Math.Round(kq.KhuyenNghi.TongTien * 1.3m), yc);
            Assert.True(kq.NangCap.TongDiem >= kq.KhuyenNghi.TongDiem);
            Assert.True(kq.NangCap.TongTien > kq.KhuyenNghi.TongTien);
            Assert.False(BoChonLinhKien.GiongNhau(kq.NangCap.CauHinh, kq.KhuyenNghi.CauHinh));
            Assert.Equal(Math.Max(0, kq.NangCap.TongTien - nganSach), kq.SoTienCanThemNangCap);
        }
    }

    [Theory]
    [InlineData("VANPHONG", 15_000_000)]
    [InlineData("VANPHONG", 25_000_000)]
    [InlineData("GAMEAAA", 40_450_000)]
    [InlineData("LAPTRINH", 30_000_000)]
    public async Task KhuyenNghi_DungSatNganSach_NangCapKhacRo(string maHoSo, decimal nganSach)
    {
        var (rec, _) = await TaoAsync();

        var kq = await rec.DeXuatAsync(YeuCau(maHoSo, nganSach));
        output.WriteLine($"{maHoSo} {nganSach:N0}: KN {kq.KhuyenNghi?.TongTien:N0}, NC {kq.NangCap?.TongTien:N0}");

        Assert.True(kq.DuNganSach);
        Assert.True(kq.KhuyenNghi!.TongTien <= nganSach);
        // Tận dụng ngân sách: còn dư không quá 15%
        Assert.True(kq.KhuyenNghi.TongTien >= nganSach * 0.85m, $"Khuyến nghị chỉ dùng {kq.KhuyenNghi.TongTien:N0}/{nganSach:N0}");
        Assert.NotNull(kq.NangCap);
        Assert.False(BoChonLinhKien.GiongNhau(kq.NangCap!.CauHinh, kq.KhuyenNghi.CauHinh));
        Assert.True(kq.NangCap.TongTien > nganSach);
        Assert.True(kq.SoTienCanThemNangCap > 0);
    }

    [Fact]
    public async Task NganSachThap_KhongEpCauHinhKem_BaoSoTienThieu()
    {
        var (rec, _) = await TaoAsync();

        var kq = await rec.DeXuatAsync(YeuCau("GAMEAAA", 10_000_000));

        Assert.False(kq.DuNganSach);
        Assert.Null(kq.KhuyenNghi);
        Assert.NotNull(kq.NangCap);
        Assert.Equal(kq.NangCap!.TongTien - 10_000_000, kq.SoTienThieu);
        Assert.Equal(kq.SoTienThieu, kq.SoTienCanThemNangCap);
        Assert.True(kq.SoTienThieu > 0);
    }

    /// <summary>Cửa hàng mới chưa nhập gì: phải nói rõ cần nhập những nhóm nào thay vì chỉ báo không đủ.</summary>
    [Fact]
    public async Task KhoTrong_NoiRoCanNhapGi()
    {
        var (rec, _) = await TaoAsync(db => { db.LinhKiens.RemoveRange(db.LinhKiens); return db.SaveChangesAsync(); });

        var kq = await rec.DeXuatAsync(YeuCau("GAMEAAA", 25_000_000));

        Assert.False(kq.DuNganSach);
        Assert.Null(kq.NangCap);
        Assert.Contains("CPU từ 2.500 điểm, mainboard, RAM từ 16 GB, VGA từ 4.000 điểm, ổ SSD từ 512 GB, nguồn, case", kq.ThongBao);
    }

    [Fact]
    public async Task ChonPhanMemPremiere_NangYeuCauRamVaBatBuocVga()
    {
        var (rec, hoSoSv) = await TaoAsync();
        var vanPhong = (await hoSoSv.LayAsync("VANPHONG"))!;
        var premiere = (await hoSoSv.LayPhanMemAsync()).Single(p => p.MaPM == "PREMIERE");
        var yc = BoTinhYeuCau.Gop(vanPhong, [premiere]);
        Assert.Equal(32, yc.RAMToiThieuGB);
        Assert.True(yc.CanVGA);

        var kq = await rec.DeXuatAsync(YeuCau("VANPHONG", 60_000_000, "PREMIERE"));

        Assert.True(kq.DuNganSach);
        Assert.NotNull(kq.KhuyenNghi!.CauHinh.VGA);
        Assert.True(kq.KhuyenNghi.CauHinh.RAMs.Sum(r => r.DungLuongGB) >= 32);
        Assert.True(kq.KhuyenNghi.CauHinh.VGA!.VRAMGB >= premiere.VRAMToiThieuGB);
    }

    [Fact]
    public async Task VanPhongKhongCanVga_NganSachVua_CoTheDungIgpu()
    {
        var (rec, _) = await TaoAsync();

        var kq = await rec.DeXuatAsync(YeuCau("VANPHONG", 15_000_000));

        Assert.True(kq.DuNganSach);
        var ch = kq.KhuyenNghi!.CauHinh;
        Assert.True(ch.VGA is not null || ch.CPU!.CoIGPU);
    }

    [Fact]
    public async Task DanhSachThayThe_CpuKhacSocket_BaoDo_XepSauCpuTuongThich()
    {
        var (rec, _) = await TaoAsync();
        var kq = await rec.DeXuatAsync(YeuCau("GAMEAAA", 40_000_000));
        var ch = kq.KhuyenNghi!.CauHinh;

        var ds = await rec.LayDanhSachThayTheAsync(ch, MaNhomLinhKien.CPU, "GAMEAAA");

        Assert.NotEmpty(ds);
        var khacSocket = ds.Where(l => ((CPU)l.LinhKien).MaSocket != ch.Mainboard!.MaSocket).ToList();
        Assert.NotEmpty(khacSocket);
        Assert.All(khacSocket, l => Assert.Equal(MucDoLoi.Loi, l.MucDo));
        Assert.True(ds.TakeWhile(l => l.MucDo != MucDoLoi.Loi).Count() >= 1);
        Assert.Equal(0, ds.Single(l => l.LinhKien.MaLK == ch.CPU!.MaLK).ChenhLech);
    }

    [Fact]
    public async Task DanhGia_SauKhiDoiRamDDR4_BaoLoi()
    {
        var (rec, _) = await TaoAsync();
        var kq = await rec.DeXuatAsync(YeuCau("GAMEFPS", 30_000_000));
        var ch = kq.KhuyenNghi!.CauHinh.SaoChep();
        var ramKhac = ch.Mainboard!.LoaiRAM == LoaiRAM.DDR5
            ? new RAM { MaLK = "X", LoaiRAM = LoaiRAM.DDR4, DungLuongGB = 16, SoThanh = 2, GiaBan = 1 }
            : new RAM { MaLK = "X", LoaiRAM = LoaiRAM.DDR5, DungLuongGB = 16, SoThanh = 2, GiaBan = 1 };
        BoChonLinhKien.DatNhom(ch, MaNhomLinhKien.RAM, ramKhac);

        var pa = await rec.DanhGiaAsync(ch, "GAMEFPS");

        Assert.Equal(MucDoLoi.Loi, pa.TrangThai);
        Assert.Contains(pa.KetQuaKiemTra, k => k.MaQuyTac == "R3");
    }

    [Fact]
    public async Task NganSachKhongHopLe_BaoLoi()
    {
        var (rec, _) = await TaoAsync();
        await Assert.ThrowsAsync<ValidationException>(() => rec.DeXuatAsync(YeuCau("GAMEAAA", 0)));
        await Assert.ThrowsAsync<ValidationException>(() => rec.DeXuatAsync(YeuCau("KHONGCO", 20_000_000)));
    }

    // ===================== Hồ sơ nhu cầu =====================

    [Fact]
    public async Task ThemHoSoMoi_DungDeXuatNgayKhongCanSuaCode()
    {
        var (rec, hoSoSv) = await TaoAsync();
        var hs = new HoSoNhuCau
        {
            TenHoSo = "Chơi game MOBA", CanVGARoi = true, RAMToiThieuGB = 16, SSDToiThieuGB = 500,
            DiemCPUToiThieu = 2000, DiemVGAToiThieu = 1500,
            PhanBoNganSachs =
            [
                new() { MaNhom = "CPU", TyLe = 30, MucDoUuTien = 30 }, new() { MaNhom = "VGA", TyLe = 30, MucDoUuTien = 30 },
                new() { MaNhom = "MAIN", TyLe = 12 }, new() { MaNhom = "RAM", TyLe = 10 }, new() { MaNhom = "OCUNG", TyLe = 8 },
                new() { MaNhom = "PSU", TyLe = 6 }, new() { MaNhom = "CASE", TyLe = 4 },
            ],
        };

        var ma = await hoSoSv.LuuAsync(hs);
        var kq = await rec.DeXuatAsync(YeuCau(ma, 20_000_000));

        Assert.Equal("CHOIGAMEMOBA", ma);
        Assert.True(kq.DuNganSach);
        Assert.DoesNotContain(kq.KhuyenNghi!.KetQuaKiemTra, k => k.LaLoi());
    }

    [Fact]
    public async Task LuuHoSo_TongTyLeKhac100_BaoLoi()
    {
        var (_, hoSoSv) = await TaoAsync();
        var hs = (await hoSoSv.LayAsync("GAMEAAA"))!;
        hs.PhanBoNganSachs.First().TyLe += 5;

        var ex = await Assert.ThrowsAsync<ValidationException>(() => hoSoSv.LuuAsync(hs));
        Assert.Contains("105", ex.Message);
    }

    [Fact]
    public async Task SuaHoSo_ThayToanBoPhanBo()
    {
        var (_, hoSoSv) = await TaoAsync();
        var hs = (await hoSoSv.LayAsync("VANPHONG"))!;
        hs.PhanBoNganSachs = [new() { MaNhom = "CPU", TyLe = 60 }, new() { MaNhom = "MAIN", TyLe = 40 }];
        hs.RAMToiThieuGB = 16;

        await hoSoSv.LuuAsync(hs);
        var sau = (await hoSoSv.LayAsync("VANPHONG"))!;

        Assert.Equal(2, sau.PhanBoNganSachs.Count);
        Assert.Equal(16, sau.RAMToiThieuGB);
        Assert.True(sau.KiemTraTongTyLe());
    }

    [Fact]
    public async Task ThemPhanMem_SinhMa_VaDungDuocKhiDeXuat()
    {
        var (rec, hoSoSv) = await TaoAsync();

        var ma = await hoSoSv.LuuPhanMemAsync(new PhanMem { TenPM = "DaVinci Resolve", CanVGARoi = true, RAMToiThieuGB = 32, DiemVGAToiThieu = 4000, VRAMToiThieuGB = 8 });
        var kq = await rec.DeXuatAsync(YeuCau("LAPTRINH", 60_000_000, ma));

        Assert.Equal("DAVINCIRESOLVE", ma);
        Assert.True(kq.KhuyenNghi!.CauHinh.VGA!.DiemHieuNang >= 4000);
    }
}
