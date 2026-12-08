using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Services;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Quotation.Services;
using PCManagement.Application.Settings.Services;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.Export;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Infrastructure.Repositories.Catalog;
using PCManagement.Infrastructure.Repositories.Quotation;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Quotation;

public class BaoGiaServiceTests
{
    static BaoGiaServiceTests() => QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

    private sealed class AnhGia : IImageStorage
    {
        public string ThuMucAnh => "";
        public Task<string> LuuAnhAsync(string duongDanNguon, CancellationToken ct = default) => Task.FromResult("");
        public string? LayDuongDanDayDu(string? tenFile) => null;
    }

    private sealed class NguoiDungGia : INguoiDungHienTai
    {
        public string MaND => "ND001";
        public string HoTen => "Chủ cửa hàng";
        public bool LaChuCuaHang => true;
    }

    private static async Task<(BaoGiaService Sv, LinhKienService LinhKien, InMemoryDbFactory Db)> TaoAsync()
    {
        var f = new InMemoryDbFactory();
        await using (var db = f.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var anh = new AnhGia();
        var linhKien = new LinhKienService(new LinhKienRepository(f), new Repository<NhomLinhKien>(f), new Repository<Hang>(f), anh, new NguoiDungGia());
        var caiDat = new CaiDatService(new Repository<CaiDat>(f), anh);
        var sv = new BaoGiaService(new BaoGiaRepository(f), linhKien, caiDat, anh, new NguoiDungGia(),
            new QuestPdfBaoGiaExporter(), new ClosedXmlBaoGiaExporter());
        return (sv, linhKien, f);
    }

    private static async Task<CauHinh> CauHinhMauAsync(LinhKienService lk)
    {
        async Task<T> Lay<T>(string ma) where T : LinhKien
            => (T)(await lk.LayUngVienAsync(ma[..3] switch { "CPU" => "CPU", "RAM" => "RAM", _ => "VGA" }, decimal.MaxValue)).Single(x => x.MaLK == ma);
        var ram = await Lay<RAM>("RAM006");
        return new CauHinh { CPU = await Lay<CPU>("CPU009"), RAMs = [ram, ram], VGA = await Lay<VGA>("VGA004") };
    }

    private static async Task<BaoGiaDto> BaoGiaMauAsync(BaoGiaService sv, LinhKienService lk, string sdt = "0901234567")
    {
        var bg = await sv.TaoTuCauHinhAsync(await CauHinhMauAsync(lk), "GAMEAAA", MucCauHinh.KhuyenNghi);
        bg.TenKhachHang = "Nguyễn Văn An";
        bg.SoDienThoai = sdt;
        bg.ChietKhau = 290_000;
        return bg;
    }

    [Fact]
    public async Task TaoTuCauHinh_GopDongTrung_LayVatVaHieuLucTuCaiDat()
    {
        var (sv, lk, _) = await TaoAsync();

        var bg = await sv.TaoTuCauHinhAsync(await CauHinhMauAsync(lk), "GAMEAAA", MucCauHinh.KhuyenNghi);

        Assert.Equal(3, bg.Dong.Count);
        Assert.Equal(2, bg.Dong.Single(d => d.MaLK == "RAM006").SoLuong);
        Assert.Equal(10m, bg.ThueVAT);
        Assert.Equal(DateTime.Today.AddDays(7), bg.HieuLucDen);
        Assert.Equal(string.Empty, bg.MaBG);
        // 3.990.000 + 2 × 2.790.000 + 7.990.000 = 17.560.000
        Assert.Equal(17_560_000m, bg.TamTinh);
    }

    [Fact]
    public async Task Luu_BaoGiaMoi_SinhSoTheoNgay_TaoKhachHang_TinhTongDung()
    {
        var (sv, lk, db) = await TaoAsync();

        var ma = await sv.LuuAsync(await BaoGiaMauAsync(sv, lk));
        var ma2 = await sv.LuuAsync(await BaoGiaMauAsync(sv, lk));

        var ngay = DateTime.Now.ToString("yyyyMMdd");
        Assert.Equal($"BG{ngay}001", ma);
        Assert.Equal($"BG{ngay}002", ma2);
        var bg = (await sv.LayAsync(ma))!;
        Assert.Equal($"BG-{ngay}-001", bg.SoBaoGia);
        // (17.560.000 − 290.000) × 1,1 = 18.997.000
        Assert.Equal(18_997_000m, bg.TongTien);
        Assert.Equal("Chủ cửa hàng", bg.NguoiLap);

        await using var ctx = db.CreateDbContext();
        Assert.Equal(1, await ctx.KhachHangs.CountAsync());     // cùng SĐT → cùng khách
        Assert.Equal(18_997_000m, (await ctx.BaoGias.SingleAsync(b => b.MaBG == ma)).TongTien);
    }

    [Fact]
    public async Task Luu_CungSoDienThoai_CapNhatTenKhach()
    {
        var (sv, lk, _) = await TaoAsync();
        await sv.LuuAsync(await BaoGiaMauAsync(sv, lk));

        var bg2 = await BaoGiaMauAsync(sv, lk);
        bg2.TenKhachHang = "Nguyễn Văn An (cty ABC)";
        await sv.LuuAsync(bg2);

        var kh = await sv.TimKhachHangAsync("0901234567");
        Assert.Equal("Nguyễn Văn An (cty ABC)", kh!.HoTen);
    }

    [Fact]
    public async Task GiaDuocChupLai_DoiGiaKhoSauDo_BaoGiaCuKhongDoi()
    {
        var (sv, lk, _) = await TaoAsync();
        var ma = await sv.LuuAsync(await BaoGiaMauAsync(sv, lk));

        var cpu = (await lk.LayChiTietAsync("CPU009"))!;
        cpu.GiaBan = 4_500_000;
        await lk.SuaAsync(cpu);

        var bg = (await sv.LayAsync(ma))!;
        Assert.Equal(3_990_000m, bg.Dong.Single(d => d.MaLK == "CPU009").DonGia);
        Assert.Equal(18_997_000m, bg.TongTien);
    }

    [Fact]
    public async Task SuaBaoGia_ThayDong_CapNhatTong()
    {
        var (sv, lk, _) = await TaoAsync();
        var ma = await sv.LuuAsync(await BaoGiaMauAsync(sv, lk));

        var bg = (await sv.LayAsync(ma))!;
        bg.Dong.RemoveAll(d => d.MaLK == "VGA004");
        bg.Dong.Add(await sv.TaoDongAsync("VGA005"));
        bg.ChietKhau = 0;
        await sv.LuuAsync(bg);

        var sau = (await sv.LayAsync(ma))!;
        Assert.Contains(sau.Dong, d => d.MaLK == "VGA005");
        Assert.DoesNotContain(sau.Dong, d => d.MaLK == "VGA004");
        Assert.Equal(Math.Round(sau.TamTinh * 1.1m), sau.TongTien);
    }

    [Theory]
    [InlineData("", 0, "tên khách")]
    [InlineData("Khách", 99_000_000, "Chiết khấu")]
    public async Task Luu_DuLieuSai_BaoLoi(string ten, int chietKhau, string chuaChu)
    {
        var (sv, lk, _) = await TaoAsync();
        var bg = await BaoGiaMauAsync(sv, lk);
        bg.TenKhachHang = ten;
        bg.ChietKhau = chietKhau;

        var ex = await Assert.ThrowsAsync<ValidationException>(() => sv.LuuAsync(bg));
        Assert.Contains(chuaChu, ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("090123456", null, "10 chữ số")]          // 9 số
    [InlineData("09012345678", null, "10 chữ số")]        // 11 số
    [InlineData("0901 234 56", null, "10 chữ số")]        // có dấu cách
    [InlineData("+840901234", null, "10 chữ số")]
    [InlineData("0901234567", "an@yahoo.com", "Email chưa đúng định dạng")]
    [InlineData("0901234567", "an@gmail", "Email chưa đúng định dạng")]
    [InlineData("0901234567", "an gmail.com", "Email chưa đúng định dạng")]
    public async Task Luu_SdtHoacEmailSai_BaoLoi(string sdt, string? email, string chuaChu)
    {
        var (sv, lk, _) = await TaoAsync();
        var bg = await BaoGiaMauAsync(sv, lk, sdt);
        bg.Email = email;

        var ex = await Assert.ThrowsAsync<ValidationException>(() => sv.LuuAsync(bg));
        Assert.Contains(chuaChu, ex.Message);
    }

    [Theory]
    [InlineData("an.nguyen@gmail.com")]
    [InlineData("An.Nguyen@Gmail.com")]
    [InlineData(null)]
    public async Task Luu_SdtMuoiSo_EmailGmail_HopLe(string? email)
    {
        var (sv, lk, _) = await TaoAsync();
        var bg = await BaoGiaMauAsync(sv, lk, "0987654321");
        bg.Email = email;

        var ma = await sv.LuuAsync(bg);

        Assert.Equal(email, (await sv.LayAsync(ma))!.Email);
    }

    [Fact]
    public async Task BaoHanhDen_MacDinhTrong_LuuVaDocLaiDung()
    {
        var (sv, lk, _) = await TaoAsync();
        var bg = await BaoGiaMauAsync(sv, lk);
        Assert.Null(bg.BaoHanhDen);

        var ma = await sv.LuuAsync(bg);
        Assert.Null((await sv.LayAsync(ma))!.BaoHanhDen);

        var sua = (await sv.LayAsync(ma))!;
        sua.BaoHanhDen = DateTime.Today.AddMonths(36);
        await sv.LuuAsync(sua);
        Assert.Equal(DateTime.Today.AddMonths(36), (await sv.LayAsync(ma))!.BaoHanhDen);
    }

    [Fact]
    public async Task BaoHanhDen_TruocNgayBaoGia_BaoLoi()
    {
        var (sv, lk, _) = await TaoAsync();
        var bg = await BaoGiaMauAsync(sv, lk);
        bg.BaoHanhDen = DateTime.Today.AddDays(-1);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => sv.LuuAsync(bg));
        Assert.Contains("Bảo hành đến", ex.Message);
    }

    [Fact]
    public async Task Luu_KhongCoDong_BaoLoi()
    {
        var (sv, _, _) = await TaoAsync();
        var bg = await sv.TaoTrongAsync();
        bg.TenKhachHang = "Khách";
        await Assert.ThrowsAsync<ValidationException>(() => sv.LuuAsync(bg));
    }

    [Fact]
    public async Task TrangThai_ChotRoiKhongSuaKhongMoLaiDuoc()
    {
        var (sv, lk, _) = await TaoAsync();
        var ma = await sv.LuuAsync(await BaoGiaMauAsync(sv, lk));

        await sv.DoiTrangThaiAsync(ma, TrangThaiBaoGia.DaGui);
        await sv.DoiTrangThaiAsync(ma, TrangThaiBaoGia.DaChot);

        Assert.Equal(TrangThaiBaoGia.DaChot, (await sv.LayAsync(ma))!.TrangThai);
        await Assert.ThrowsAsync<ValidationException>(() => sv.DoiTrangThaiAsync(ma, TrangThaiBaoGia.Nhap));
        var bg = (await sv.LayAsync(ma))!;
        bg.GhiChu = "sửa sau khi chốt";
        await Assert.ThrowsAsync<ValidationException>(() => sv.LuuAsync(bg));
    }

    [Fact]
    public async Task NhanBan_ChuaLuu_LayGiaHienTai()
    {
        var (sv, lk, _) = await TaoAsync();
        var ma = await sv.LuuAsync(await BaoGiaMauAsync(sv, lk));
        await sv.DoiTrangThaiAsync(ma, TrangThaiBaoGia.Huy);
        var cpu = (await lk.LayChiTietAsync("CPU009"))!;
        cpu.GiaBan = 3_790_000;
        await lk.SuaAsync(cpu);

        var banSao = await sv.NhanBanAsync(ma);

        Assert.Equal(string.Empty, banSao.MaBG);
        Assert.Equal(TrangThaiBaoGia.Nhap, banSao.TrangThai);
        Assert.Equal("Nguyễn Văn An", banSao.TenKhachHang);
        Assert.Equal(3_790_000m, banSao.Dong.Single(d => d.MaLK == "CPU009").DonGia);
        var maMoi = await sv.LuuAsync(banSao);
        Assert.NotEqual(ma, maMoi);
    }

    [Fact]
    public async Task TimKiem_TheoTenSdtNgay()
    {
        var (sv, lk, _) = await TaoAsync();
        await sv.LuuAsync(await BaoGiaMauAsync(sv, lk, "0901234567"));
        var b = await BaoGiaMauAsync(sv, lk, "0988888888");
        b.TenKhachHang = "Trần Thị Bình";
        await sv.LuuAsync(b);

        Assert.Equal(2, (await sv.TimKiemAsync(null, null, null)).Count);
        Assert.Single(await sv.TimKiemAsync("Bình", null, null));
        Assert.Single(await sv.TimKiemAsync(null, "0901", null));
        Assert.Equal(2, (await sv.TimKiemAsync(null, null, DateTime.Today)).Count);
        Assert.Empty(await sv.TimKiemAsync(null, null, DateTime.Today.AddDays(-3)));
    }

    // ===================== Xuất file =====================

    [Fact]
    public async Task XuatPdf_TaoFilePdfHopLe()
    {
        var (sv, lk, _) = await TaoAsync();
        var ma = await sv.LuuAsync(await BaoGiaMauAsync(sv, lk));
        var file = Path.Combine(Path.GetTempPath(), $"bg-{Guid.NewGuid():N}.pdf");
        try
        {
            await sv.XuatPdfAsync(ma, file);

            var bytes = await File.ReadAllBytesAsync(file);
            Assert.True(bytes.Length > 5_000);
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public async Task XuatExcel_CongThucTinhRaDungTongTien()
    {
        var (sv, lk, _) = await TaoAsync();
        var ma = await sv.LuuAsync(await BaoGiaMauAsync(sv, lk));
        var bg = (await sv.LayAsync(ma))!;
        var file = Path.Combine(Path.GetTempPath(), $"bg-{Guid.NewGuid():N}.xlsx");
        try
        {
            await sv.XuatExcelAsync(ma, file);

            using var wb = new XLWorkbook(file);
            var ws = wb.Worksheet(1);
            var oTong = ws.CellsUsed().Single(c => c.GetString() == "TỔNG CỘNG");
            var tong = ws.Cell(oTong.Address.RowNumber, 6);
            Assert.True(tong.HasFormula);
            Assert.Equal((double)bg.TongTien, tong.Value.GetNumber());
            Assert.Contains(ws.CellsUsed(), c => c.GetString() == "Nguyễn Văn An");
            Assert.Contains(ws.CellsUsed(), c => c.GetString() == "AMD Ryzen 5 7500F");
        }
        finally
        {
            File.Delete(file);
        }
    }
}
