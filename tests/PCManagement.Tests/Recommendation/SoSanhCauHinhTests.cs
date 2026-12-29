using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Recommendation.Dtos;
using PCManagement.Application.Recommendation.Services;
using PCManagement.Application.Settings.Services;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.Export;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Recommendation;

public class SoSanhCauHinhTests
{
    static SoSanhCauHinhTests() => QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

    private sealed class AnhGia : IImageStorage
    {
        public string ThuMucAnh => "";
        public Task<string> LuuAnhAsync(string duongDanNguon, CancellationToken ct = default) => Task.FromResult("");
        public string? LayDuongDanDayDu(string? tenFile) => null;
    }

    private static SoSanhCauHinhService TaoService()
        => new(new CaiDatService(new Repository<CaiDat>(new InMemoryDbFactory()), new AnhGia()), new SoSanhCauHinhExporter());

    private static readonly CPU Cpu = new() { MaLK = "CPU1", TenLK = "CPU A", GiaBan = 4_000_000, DiemHieuNang = 20_000 };
    private static readonly RAM Ram = new() { MaLK = "RAM1", TenLK = "RAM 8GB", GiaBan = 500_000, DungLuongGB = 8 };
    private static readonly VGA Vga = new() { MaLK = "VGA1", TenLK = "VGA B", GiaBan = 6_000_000, DiemHieuNang = 15_000 };

    /// <summary>Khuyến nghị: CPU + 2 RAM = 5 triệu, không VGA.</summary>
    private static PhuongAn KhuyenNghi() => new() { Muc = MucCauHinh.KhuyenNghi, CauHinh = new CauHinh { CPU = Cpu, RAMs = [Ram, Ram] } };

    /// <summary>Nâng cấp: cùng CPU, 4 RAM, thêm VGA = 12 triệu, có một lưu ý.</summary>
    private static PhuongAn NangCap() => new()
    {
        Muc = MucCauHinh.CaoCap,
        CauHinh = new CauHinh { CPU = Cpu, RAMs = [Ram, Ram, Ram, Ram], VGA = Vga },
        KetQuaKiemTra = [new KetQuaKiemTra("R5", MucDoLoi.CanhBao, "Nguồn hơi sát công suất")],
    };

    [Fact]
    public void Lap_GopLinhKienTrung_DanhDauNhomKhac()
    {
        var ss = TaoService().Lap("Gaming", 10_000_000, KhuyenNghi(), NangCap());

        Assert.Equal(["CPU", "RAM", "VGA"], ss.Dong.Select(d => d.Nhom));      // nhóm cả hai đều không có thì bỏ
        Assert.Equal([false, true, true], ss.Dong.Select(d => d.Khac));
        Assert.Equal("RAM 8GB ×2", ss.Dong[1].KhuyenNghi!.TenLK);
        Assert.Equal(1_000_000m, ss.Dong[1].ChenhLech);
        Assert.Null(ss.Dong[2].KhuyenNghi);
        Assert.Equal(2, ss.SoNhomKhac);
        Assert.Equal(7_000_000m, ss.ChenhLech);
        Assert.Equal(ss.ChenhLech, ss.Dong.Sum(d => d.ChenhLech));
        Assert.Equal((16, 32), (ss.KhuyenNghi!.RamGB, ss.NangCap!.RamGB));
    }

    [Fact]
    public void Lap_ThieuMotPhuongAn_KhongTinhChenhLech()
    {
        var ss = TaoService().Lap("Gaming", 1_000_000, null, NangCap());
        Assert.False(ss.DuHaiPhuongAn);
        Assert.Null(ss.ChenhLech);
        Assert.Equal(0, ss.SoNhomKhac);
    }

    [Fact]
    public void Lap_ChuaCoPhuongAn_BaoLoi()
        => Assert.Throws<BusinessException>(() => TaoService().Lap("Gaming", 1_000_000, null, null));

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task XuatPdf_RaFile(bool coKhuyenNghi, bool coNangCap)
    {
        var sv = TaoService();
        var file = Path.Combine(Path.GetTempPath(), $"PCM_SoSanh_{Guid.NewGuid():N}.pdf");
        try
        {
            await sv.XuatPdfAsync(sv.Lap("Gaming", 10_000_000, coKhuyenNghi ? KhuyenNghi() : null, coNangCap ? NangCap() : null), file);
            Assert.Equal("%PDF"u8.ToArray(), (await File.ReadAllBytesAsync(file))[..4]);
        }
        finally
        {
            File.Delete(file);
        }
    }
}
