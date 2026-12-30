using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Compatibility;
using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Recommendation.Dtos;
using PCManagement.Application.Recommendation.Services;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.Persistence.Seed;

namespace PCManagement.Tests.Recommendation;

/// <summary>
/// Thuật toán chọn cấu hình trên kho nhỏ, giống cửa hàng mới tự nhập vài món mỗi nhóm.
/// Các test ngẫu nhiên so với vét cạn mọi tổ hợp, nên "rẻ nhất" và "điểm cao nhất" phải đúng nghĩa đen.
/// </summary>
public class BoChonLinhKienTests
{
    private static readonly ICompatibilityEngine Engine =
        new ServiceCollection().AddCompatibilityModule().BuildServiceProvider().GetRequiredService<ICompatibilityEngine>();
    private static readonly BoiCanhKiemTra BoiCanh = new() { ChipsetDoiCPUs = BangChipset.Tao() };

    private static readonly YeuCauCauHinh KhongCanVga = new()
    {
        RAMToiThieuGB = 16, SSDToiThieuGB = 500, DiemCPUToiThieu = 1000,
        TyLe = new Dictionary<string, decimal> { ["CPU"] = 30, ["MAIN"] = 15, ["RAM"] = 15, ["VGA"] = 10, ["OCUNG"] = 12, ["PSU"] = 8, ["CASE"] = 6, ["TANNHIET"] = 4 },
        UuTien = new Dictionary<string, int> { ["CPU"] = 30, ["MAIN"] = 15, ["RAM"] = 15, ["VGA"] = 10, ["OCUNG"] = 12, ["PSU"] = 8, ["CASE"] = 6, ["TANNHIET"] = 4 },
    };

    // ---------------- Dựng kho ----------------
    private static T Lk<T>(T lk, string nhom, string ma, decimal gia) where T : LinhKien
    {
        (lk.MaNhom, lk.MaLK, lk.TenLK, lk.GiaBan, lk.SoLuongTon) = (nhom, ma, ma, gia, 5);
        return lk;
    }

    private static CPU Cpu(string ma, decimal gia, int diem, bool igpu = true, string socket = "LGA1700", string doi = "Core 12th", string ram = "DDR4,DDR5", int tdp = 65, bool kemTan = true)
        => Lk(new CPU { MaSocket = socket, DoiCPU = doi, LoaiRAMHoTro = ram, DiemHieuNang = diem, CoIGPU = igpu, TDP = tdp, KemTanNhiet = kemTan }, "CPU", ma, gia);
    private static Mainboard Mb(string ma, decimal gia, LoaiRAM ram, string chipset = "B760", string socket = "LGA1700", FormFactor ff = FormFactor.mATX, int khe = 4, int m2 = 2)
        => Lk(new Mainboard { MaSocket = socket, Chipset = chipset, LoaiRAM = ram, FormFactor = ff, SoKheRAM = khe, RAMToiDaGB = khe * 48, SoKheM2 = m2, SoCongSATA = 4 }, "MAIN", ma, gia);
    private static RAM Ram(string ma, decimal gia, LoaiRAM loai, int gb = 16, int thanh = 1)
        => Lk(new RAM { LoaiRAM = loai, DungLuongGB = gb, SoThanh = thanh }, "RAM", ma, gia);
    private static VGA Vga(string ma, decimal gia, int diem) => Lk(new VGA { DiemHieuNang = diem, VRAMGB = 8, ChieuDaiMM = 200, TDP = 100, SoDauNguonPhu = 1 }, "VGA", ma, gia);
    private static OCung Ssd(string ma, decimal gia, int gb = 500, GiaoTiepOCung gt = GiaoTiepOCung.M2) => Lk(new OCung { DungLuongGB = gb, GiaoTiep = gt, LoaiOCung = LoaiOCung.SSD }, "OCUNG", ma, gia);
    private static PSU Psu(string ma, decimal gia, int w = 650) => Lk(new PSU { CongSuatW = w, SoDauPCIe = 2 }, "PSU", ma, gia);
    private static CaseMayTinh Case(string ma, decimal gia, FormFactor ff = FormFactor.ATX, int vga = 360, int tan = 165)
        => Lk(new CaseMayTinh { FormFactorToiDa = ff, VGAToiDaMM = vga, TanNhietToiDaMM = tan }, "CASE", ma, gia);
    private static TanNhiet Tan(string ma, decimal gia, int cao = 150, int tdp = 200)
        => Lk(new TanNhiet { Loai = LoaiTanNhiet.Khi, ChieuCaoMM = cao, TDPToiDa = tdp, TanNhietSockets = [new TanNhietSocket { MaLK = ma, MaSocket = "LGA1700" }] }, "TANNHIET", ma, gia);

    private static readonly string[] CacNhom = ["CPU", "MAIN", "RAM", "VGA", "OCUNG", "PSU", "CASE", "TANNHIET"];
    private static Dictionary<string, IReadOnlyList<LinhKien>> Kho(params LinhKien[] ds)
        => CacNhom.ToDictionary(n => n, n => (IReadOnlyList<LinhKien>)ds.Where(l => l.MaNhom == n).ToList());
    private static BoChonLinhKien Bo(Dictionary<string, IReadOnlyList<LinhKien>> kho, YeuCauCauHinh yc) => new(kho, yc, Engine, BoiCanh);
    private static string Ma(CauHinh ch) => string.Join(" ", ch.TatCaLinhKien().Select(l => l.MaLK));

    // ---------------- Các ca bản 2.7 làm sai ----------------

    /// <summary>Mainboard rẻ nhất chỉ nhận DDR4 mà kho chỉ có RAM DDR5: phải chọn mainboard kia, không được báo kho thiếu linh kiện.</summary>
    [Fact]
    public void MainReNhatKhongCoRamHop_ChonMainKhac()
    {
        var bo = Bo(Kho(Cpu("CPU1", 3_000_000, 2000), Mb("DDR4", 1_900_000, LoaiRAM.DDR4), Mb("DDR5", 3_000_000, LoaiRAM.DDR5),
            Ram("RAM5", 1_400_000, LoaiRAM.DDR5), Ssd("SSD1", 1_000_000), Psu("PSU1", 600_000), Case("CASE1", 700_000)), KhongCanVga);

        Assert.Equal("CPU1 DDR5 RAM5 SSD1 PSU1 CASE1", Ma(bo.TimReNhat()!.CauHinh));
    }

    /// <summary>Mainboard rẻ hơn 300 nghìn nhưng kéo theo RAM đắt hơn 1 triệu: phải tính cả bộ.</summary>
    [Fact]
    public void ReNhat_TinhCaBo_KhongTinhTungMon()
    {
        var bo = Bo(Kho(Cpu("CPU1", 3_000_000, 2000), Mb("DDR5", 2_700_000, LoaiRAM.DDR5), Mb("DDR4", 3_000_000, LoaiRAM.DDR4),
            Ram("RAM4", 1_000_000, LoaiRAM.DDR4), Ram("RAM5", 2_000_000, LoaiRAM.DDR5), Ssd("SSD1", 1_000_000), Psu("PSU1", 600_000), Case("CASE1", 700_000)), KhongCanVga);

        Assert.Equal("CPU1 DDR4 RAM4 SSD1 PSU1 CASE1", Ma(bo.TimReNhat()!.CauHinh));
    }

    /// <summary>Hai thanh 8 GB giá 700 nghìn mỗi thanh đắt hơn một thanh 16 GB giá 1,2 triệu.</summary>
    [Fact]
    public void ChonRam_SoTongTien_KhongSoGiaMotThanh()
    {
        var bo = Bo(Kho(Cpu("CPU1", 3_000_000, 2000), Mb("M1", 2_000_000, LoaiRAM.DDR4), Ram("R8", 700_000, LoaiRAM.DDR4, 8), Ram("R16", 1_200_000, LoaiRAM.DDR4),
            Ssd("SSD1", 1_000_000), Psu("PSU1", 600_000), Case("CASE1", 700_000)), KhongCanVga);

        Assert.Equal("CPU1 M1 R16 SSD1 PSU1 CASE1", Ma(bo.TimReNhat()!.CauHinh));
    }

    /// <summary>Nhu cầu không cần VGA nhưng CPU không có iGPU thì ghép VGA rẻ nhất, không phải VGA mạnh nhất.</summary>
    [Fact]
    public void KhongCanVga_CpuKhongCoIGPU_GhepVgaReNhat()
    {
        var bo = Bo(Kho(Cpu("CPU1", 2_000_000, 2000, igpu: false), Mb("M1", 2_000_000, LoaiRAM.DDR4), Ram("R1", 1_000_000, LoaiRAM.DDR4),
            Vga("V1", 3_000_000, 900), Vga("V2", 9_000_000, 4000), Vga("V3", 19_000_000, 6000), Vga("V4", 40_000_000, 8800),
            Ssd("SSD1", 1_000_000), Psu("PSU1", 600_000), Case("CASE1", 700_000)), KhongCanVga);

        Assert.Equal("V1", bo.TimReNhat()!.CauHinh.VGA!.MaLK);
    }

    /// <summary>Tản rẻ nhất quá cao nên phải mua case rộng đắt tiền: lấy tản thấp với case hẹp thì cả cặp rẻ hơn.</summary>
    [Fact]
    public void TanVaCase_ChonCapReNhatVuaNhau()
    {
        var bo = Bo(Kho(Cpu("CPU1", 5_000_000, 3900, tdp: 125, kemTan: false), Mb("M1", 2_000_000, LoaiRAM.DDR4), Ram("R1", 1_000_000, LoaiRAM.DDR4), Ssd("SSD1", 1_000_000), Psu("PSU1", 600_000),
            Tan("CAO", 400_000, cao: 160), Tan("THAP", 700_000, cao: 120), Case("HEP", 600_000, tan: 130), Case("RONG", 1_600_000, tan: 170)), KhongCanVga);

        Assert.Equal("CPU1 M1 R1 SSD1 PSU1 HEP THAP", Ma(bo.TimReNhat()!.CauHinh));
    }

    /// <summary>
    /// Kho 80 CPU: món hợp nhất với ngân sách nằm giữa danh sách, không thuộc nhóm mạnh nhất hay rẻ nhất, và khác socket
    /// với hai nhóm đó nên bước nâng cấp từng món không với tới được.
    /// </summary>
    [Fact]
    public void KhoNhieuCpu_XetCaTamTrung()
    {
        var cpus = Enumerable.Range(1, 80).Select(i => (LinhKien)(i is > 5 and <= 55
            ? Cpu($"C{i:00}", i * 500_000, 1000 + i * 50, socket: "AM5", doi: "Ryzen 7000", ram: "DDR5")
            : Cpu($"C{i:00}", i * 500_000, 1000 + i * 50)));
        var bo = Bo(Kho([.. cpus, Mb("M1", 2_000_000, LoaiRAM.DDR4), Mb("M2", 2_000_000, LoaiRAM.DDR5, "B650", "AM5"), Ram("R1", 1_000_000, LoaiRAM.DDR4), Ram("R2", 1_000_000, LoaiRAM.DDR5),
            Ssd("SSD1", 1_000_000), Psu("PSU1", 600_000), Case("CASE1", 400_000)]), KhongCanVga);

        var kq = bo.TimTotNhat(20_000_000, MucCauHinh.KhuyenNghi)!;   // phần còn lại hết 5 triệu, dành được 15 triệu cho CPU

        Assert.Equal("C30", kq.CauHinh.CPU!.MaLK);
    }

    /// <summary>Máy dùng iGPU còn dư tiền: không được nâng lên CPU mạnh hơn nhưng không có iGPU, vì máy sẽ không xuất được hình.</summary>
    [Fact]
    public void NangCpu_KhiKhongCoVga_PhaiGiuCpuCoIGPU()
    {
        var bo = Bo(Kho(Cpu("IGPU", 3_000_000, 2000), Cpu("KHONG_IGPU", 5_000_000, 4000, igpu: false), Mb("M1", 2_000_000, LoaiRAM.DDR4), Ram("R1", 1_000_000, LoaiRAM.DDR4),
            Ssd("SSD1", 1_000_000), Psu("PSU1", 600_000), Case("CASE1", 700_000)), KhongCanVga);

        Assert.Equal("IGPU", bo.TimTotNhat(20_000_000, MucCauHinh.KhuyenNghi)!.CauHinh.CPU!.MaLK);
    }

    /// <summary>Phần mềm khách dùng cần VGA 8 GB: khi dư tiền không được đổi sang VGA mạnh hơn, đắt hơn mà chỉ có 6 GB.</summary>
    [Fact]
    public void NangVga_VanPhaiDuVram()
    {
        var yeu = Vga("V8GB", 5_000_000, 3000);
        var manh = Vga("V6GB", 7_000_000, 4000);
        manh.VRAMGB = 6;
        var bo = Bo(Kho(Cpu("CPU1", 3_000_000, 3000), Mb("M1", 2_000_000, LoaiRAM.DDR4), Ram("R1", 1_000_000, LoaiRAM.DDR4), yeu, manh,
            Ssd("SSD1", 1_000_000), Psu("PSU1", 600_000), Case("CASE1", 700_000)), KhongCanVga with { CanVGARoi = true, VRAMToiThieuGB = 8 });

        Assert.Equal("V8GB", bo.TimTotNhat(30_000_000, MucCauHinh.KhuyenNghi)!.CauHinh.VGA!.MaLK);
    }

    /// <summary>Tiền dư đủ mua món tốt hơn thì phải dùng, dù món đó đắt hơn một nửa phần dư.</summary>
    [Fact]
    public void LapDay_DungHetPhanDuKhiKhongConCachNaoKhac()
    {
        var bo = Bo(Kho(Cpu("CPU1", 3_000_000, 3000), Mb("M1", 2_000_000, LoaiRAM.DDR4), Ram("R1", 1_000_000, LoaiRAM.DDR4), Ssd("SSD1", 1_000_000), Psu("PSU1", 600_000),
            Case("RE", 700_000), Case("TOT", 1_700_000)), KhongCanVga);

        // Rẻ nhất 8,3 triệu, dư 1,2 triệu; case tốt đắt hơn 1 triệu
        Assert.Equal(9_300_000, bo.TimTotNhat(9_500_000, MucCauHinh.KhuyenNghi)!.TongTien);
    }

    /// <summary>Bộ rẻ nhất chỉ cần một kit RAM, nhưng còn nhiều tiền thì được nâng lên hai kit.</summary>
    [Fact]
    public void NangRam_DuocMuaHaiKit()
    {
        var bo = Bo(Kho(Cpu("CPU1", 3_000_000, 3000), Mb("M1", 2_000_000, LoaiRAM.DDR4), Ram("R16", 1_000_000, LoaiRAM.DDR4), Ram("R32", 2_300_000, LoaiRAM.DDR4, 32, 2),
            Ssd("SSD1", 1_000_000), Psu("PSU1", 600_000), Case("CASE1", 700_000)), KhongCanVga);

        Assert.Equal("CPU1 M1 R32 R32 SSD1 PSU1 CASE1", Ma(bo.TimTotNhat(20_000_000, MucCauHinh.KhuyenNghi)!.CauHinh));
    }

    // ---------------- So với vét cạn ----------------
    private static LinhKien[] KhoNgauNhien(int hat, int moiNhom)
    {
        var r = new Random(hat);
        (string Socket, string[] Doi, string[] Chipset, string Ram)[] nen =
        [
            ("LGA1700", ["Core 12th", "Core 13th"], ["H610", "B760"], "DDR4,DDR5"),
            ("AM5", ["Ryzen 7000", "Ryzen 9000"], ["B650", "B850"], "DDR5"),
        ];
        decimal Gia(int tu, int den) => r.Next(tu, den) * 100_000m;
        var ds = new List<LinhKien>();
        for (var i = 1; i <= moiNhom; i++)
        {
            var c = nen[r.Next(2)];
            ds.Add(Cpu($"CPU{i}", Gia(15, 90), r.Next(1000, 5000), r.Next(2) == 0, c.Socket, c.Doi[r.Next(2)], c.Ram, r.Next(2) == 0 ? 65 : 125, r.Next(2) == 0));
            var m = nen[r.Next(2)];
            ds.Add(Mb($"MB{i}", Gia(15, 70), m.Socket == "AM5" || r.Next(2) == 0 ? LoaiRAM.DDR5 : LoaiRAM.DDR4, m.Chipset[r.Next(2)], m.Socket, (FormFactor)r.Next(1, 5), r.Next(2) == 0 ? 2 : 4, r.Next(0, 3)));
            ds.Add(Ram($"RAM{i}", Gia(5, 35), r.Next(3) == 0 ? LoaiRAM.DDR4 : LoaiRAM.DDR5, new[] { 8, 16, 32 }[r.Next(3)], r.Next(1, 3)));
            ds.Add(Vga($"VGA{i}", Gia(25, 200), r.Next(800, 9000)));
            ((VGA)ds[^1]).ChieuDaiMM = r.Next(180, 360);
            ds.Add(Ssd($"SSD{i}", Gia(6, 30), new[] { 256, 500, 1000 }[r.Next(3)], (GiaoTiepOCung)r.Next(1, 3)));
            ds.Add(Psu($"PSU{i}", Gia(5, 30), r.Next(6, 18) * 50));
            ds.Add(Case($"CASE{i}", Gia(5, 35), (FormFactor)r.Next(1, 5), r.Next(200, 400), r.Next(60, 175)));
            ds.Add(Tan($"TAN{i}", Gia(3, 35), r.Next(37, 170), r.Next(65, 250)));
            if (r.Next(2) == 0) ((TanNhiet)ds[^1]).TanNhietSockets = [new TanNhietSocket { MaLK = $"TAN{i}", MaSocket = "AM5" }];
        }
        return [.. ds];
    }

    /// <summary>Mọi cấu hình đủ món, đạt yêu cầu và không vướng quy tắc nào ngoài R9 (cân bằng, chỉ để trừ điểm).</summary>
    private static IEnumerable<CauHinh> VetCan(Dictionary<string, IReadOnlyList<LinhKien>> kho, YeuCauCauHinh yc)
    {
        bool Duoc(CauHinh c) => Engine.KiemTra(c, BoiCanh).All(k => k.MaQuyTac == "R9" || (k.MaQuyTac == "R7" && c.TanNhiet is null));
        CauHinh Them(CauHinh c, Action<CauHinh> dat) { var x = c.SaoChep(); dat(x); return x; }
        IEnumerable<T> Lay<T>(string nhom) => kho[nhom].Cast<T>();

        return
            from cpu in Lay<CPU>("CPU").Where(c => c.DiemHieuNang >= yc.DiemCPUToiThieu)
            from vga in Lay<VGA?>("VGA").Append(null).Where(v => v is not null ? v.DiemHieuNang >= yc.DiemVGAToiThieu : !yc.CanVGA && cpu.CoIGPU)
            from main in Lay<Mainboard>("MAIN")
            let c1 = new CauHinh { CPU = cpu, VGA = vga, Mainboard = main } where Duoc(c1)
            from ram in Lay<RAM>("RAM") from kit in new[] { 1, 2 } where ram.DungLuongGB * kit >= yc.RAMToiThieuGB
            let c2 = Them(c1, x => x.RAMs = Enumerable.Repeat(ram, kit).ToList()) where Duoc(c2)
            from ssd in Lay<OCung>("OCUNG").Where(o => o.DungLuongGB >= yc.SSDToiThieuGB)
            let c3 = Them(c2, x => x.OCungs = [ssd]) where Duoc(c3)
            from tan in cpu.KemTanNhiet ? [null] : Lay<TanNhiet?>("TANNHIET")
            let c4 = Them(c3, x => x.TanNhiet = tan) where Duoc(c4)
            from vo in Lay<CaseMayTinh>("CASE")
            let c5 = Them(c4, x => x.Case = vo) where Duoc(c5)
            from psu in Lay<PSU>("PSU")
            let c6 = Them(c5, x => x.PSU = psu) where Duoc(c6)
            select c6;
    }

    [Fact]
    public void ReNhat_VaDiemCaoNhatTrongNganSach_KhopVetCan_TrenNhieuKhoNgauNhien()
    {
        var coCauHinh = 0;
        for (var hat = 0; hat < 120; hat++)
        {
            var kho = Kho(KhoNgauNhien(hat, 3));
            var bo = Bo(kho, KhongCanVga);
            var tatCa = VetCan(kho, KhongCanVga).ToList();
            var reNhat = bo.TimReNhat();
            if (tatCa.Count == 0)
            {
                Assert.Null(reNhat);
                continue;
            }
            coCauHinh++;
            Assert.True(reNhat is not null, $"kho {hat}: có {tatCa.Count} cấu hình hợp lệ nhưng báo không có");
            Assert.Equal((hat, tatCa.Min(c => c.TinhTongTien())), (hat, reNhat.TongTien));

            var nganSach = reNhat.TongTien * (1 + hat % 5 * 0.2m);
            var diemCaoNhat = tatCa.Where(c => c.TinhTongTien() <= nganSach).Max(c => bo.TaoPhuongAn(c, MucCauHinh.ThuCong, 0).TongDiem);
            var totNhat = bo.TimTotNhat(nganSach, MucCauHinh.KhuyenNghi)!;
            Assert.Equal((hat, diemCaoNhat), (hat, totNhat.TongDiem));
            Assert.True(totNhat.TongTien <= nganSach);
            Assert.DoesNotContain(totNhat.KetQuaKiemTra, k => k.LaLoi());
        }
        Assert.True(coCauHinh >= 40, $"chỉ {coCauHinh} kho có cấu hình, phép thử không còn ý nghĩa");
    }

    // ---------------- Nói rõ kho thiếu gì ----------------
    [Fact]
    public void KhoTrong_NeuDuNhomConThieu()
        => Assert.Equal(["CPU", "mainboard", "RAM", "ổ SSD", "nguồn", "case"], Bo(Kho(), KhongCanVga with { DiemCPUToiThieu = 0, RAMToiThieuGB = 0, SSDToiThieuGB = 0 }).ConThieu());

    [Fact]
    public void CoHangNhungKhongDatYeuCau_NeuMucCanDat()
    {
        var kho = Kho(Cpu("CPU1", 2_000_000, 1500), Mb("M1", 2_000_000, LoaiRAM.DDR4), Ram("R1", 500_000, LoaiRAM.DDR4, 8), Vga("V1", 3_000_000, 900),
            Ssd("SSD1", 500_000, 256), Psu("PSU1", 600_000), Case("CASE1", 700_000));
        var yc = KhongCanVga with { DiemCPUToiThieu = 2500, DiemVGAToiThieu = 4000, RAMToiThieuGB = 32, SSDToiThieuGB = 512 };

        Assert.Equal(["CPU từ 2.500 điểm", "RAM từ 32 GB", "VGA từ 4.000 điểm", "ổ SSD từ 512 GB"], Bo(kho, yc).ConThieu());
    }

    [Fact]
    public void CpuKhongKemTan_KhoKhongCoTan_NhacTanNhiet()
    {
        var kho = Kho(Cpu("CPU1", 2_000_000, 1500, kemTan: false), Mb("M1", 2_000_000, LoaiRAM.DDR4), Ram("R1", 900_000, LoaiRAM.DDR4),
            Ssd("SSD1", 900_000), Psu("PSU1", 600_000), Case("CASE1", 700_000));
        Assert.Equal(["tản nhiệt"], Bo(kho, KhongCanVga).ConThieu());
    }

    [Fact]
    public void DuMonNhungKhongLapDuocVoiNhau_KhongBaoThieuMonNao()
    {
        var kho = Kho(Cpu("CPU1", 2_000_000, 1500, socket: "AM4", doi: "Ryzen 5000", ram: "DDR4"), Mb("M1", 2_000_000, LoaiRAM.DDR4), Ram("R1", 900_000, LoaiRAM.DDR4),
            Ssd("SSD1", 900_000), Psu("PSU1", 600_000), Case("CASE1", 700_000));
        var bo = Bo(kho, KhongCanVga);
        Assert.Null(bo.TimReNhat());
        Assert.Empty(bo.ConThieu());
    }
}
