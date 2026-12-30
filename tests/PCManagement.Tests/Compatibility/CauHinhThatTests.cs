using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Compatibility;
using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;
using PCManagement.DuLieu;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Compatibility;

/// <summary>Chạy cả bộ 9 quy tắc (qua DI như ứng dụng thật) trên linh kiện của dữ liệu mẫu.</summary>
public class CauHinhThatTests
{
    private static readonly IReadOnlyList<LinhKien> Mau = DanhSachLinhKien.TaoDanhSach();
    private static T Lay<T>(string ma) where T : LinhKien => (T)Mau.Single(l => l.MaLK == ma);

    private static ICompatibilityEngine TaoEngine()
        => new ServiceCollection().AddCompatibilityModule().BuildServiceProvider().GetRequiredService<ICompatibilityEngine>();

    private static BoiCanhKiemTra BoiCanh() => new() { ChipsetDoiCPUs = BangChipset.Tao() };

    [Fact]
    public void DangKyDu9QuyTac()
    {
        var rules = new ServiceCollection().AddCompatibilityModule().BuildServiceProvider().GetServices<ICompatibilityRule>().ToList();
        Assert.Equal(9, rules.Count);
        Assert.Equal(["R1", "R2", "R3", "R4", "R5", "R6", "R7", "R8", "R9"], rules.Select(r => r.MaQuyTac).Order());
    }

    [Fact]
    public void CauHinhGameAM5_TuDuLieuMau_KhongLoiDo()
    {
        var ch = new CauHinh
        {
            CPU = Lay<CPU>("CPU009"),                 // Ryzen 5 7500F, AM5, DDR5, kèm tản
            Mainboard = Lay<Mainboard>("MB008"),      // MSI B650 TOMAHAWK, ATX
            RAMs = [Lay<RAM>("RAM006")],              // 32GB DDR5
            VGA = Lay<VGA>("VGA004"),                 // RTX 4060
            OCungs = [Lay<OCung>("SSD004")],          // NV3 1TB M.2
            PSU = Lay<PSU>("PSU003"),                 // 650W
            Case = Lay<CaseMayTinh>("CASE006"),       // Corsair 4000D
        };

        var engine = TaoEngine();
        var kq = engine.KiemTra(ch, BoiCanh());

        Assert.Equal(MucDoLoi.Hop, engine.TrangThaiTongHop(kq));
    }

    [Fact]
    public void CpuIntelTrenMainAMD_VaRamDDR4_BaoNhieuLoi()
    {
        var ch = new CauHinh
        {
            CPU = Lay<CPU>("CPU002"),                 // i5-12400F LGA1700
            Mainboard = Lay<Mainboard>("MB007"),      // A620 AM5, 2 khe DDR5
            RAMs = [Lay<RAM>("RAM002"), Lay<RAM>("RAM002")],   // DDR4, 2 kit × 2 thanh
            VGA = Lay<VGA>("VGA011"),                 // RTX 5090 575W
            PSU = Lay<PSU>("PSU001"),                 // 500W, 1 đầu PCIe
            Case = Lay<CaseMayTinh>("CASE008"),       // Lian Li A4-H2O ITX
        };

        var engine = TaoEngine();
        var kq = engine.KiemTra(ch, BoiCanh());
        var ma = kq.Where(k => k.LaLoi()).Select(k => k.MaQuyTac).Distinct().ToHashSet();

        Assert.Equal(MucDoLoi.Loi, engine.TrangThaiTongHop(kq));
        Assert.Subset(ma, new HashSet<string> { "R1", "R3", "R4", "R5", "R6" });
        Assert.Equal(MucDoLoi.Loi, kq[0].MucDo);   // lỗi đỏ xếp trước
    }

    [Fact]
    public void Ryzen9000TrenB650_ChiCanhBaoBios()
    {
        var ch = new CauHinh
        {
            CPU = Lay<CPU>("CPU011"),                 // Ryzen 7 9700X, không kèm tản
            Mainboard = Lay<Mainboard>("MB008"),      // B650
            TanNhiet = Lay<TanNhiet>("TAN004"),       // Peerless Assassin, hỗ trợ AM5
            VGA = Lay<VGA>("VGA005"),
        };

        var engine = TaoEngine();
        var kq = engine.KiemTra(ch, BoiCanh());

        Assert.Equal(MucDoLoi.CanhBao, engine.TrangThaiTongHop(kq));
        Assert.Contains(kq, k => k.MaQuyTac == "R2" && k.LyDo.Contains("BIOS"));
    }
}
