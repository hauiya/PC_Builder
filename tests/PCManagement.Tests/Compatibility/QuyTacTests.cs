using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Compatibility.Rules;
using PCManagement.Domain.Enums;
using PCManagement.Domain.Entities.Recommendation;
using static PCManagement.Tests.TestData.LinhKienMau;

namespace PCManagement.Tests.Compatibility;

/// <summary>Mỗi quy tắc ≥ 3 test: hợp lệ, vi phạm, trường hợp biên / thiếu linh kiện.</summary>
public class QuyTacTests
{
    private static IReadOnlyList<KetQuaKiemTra> Chay(ICompatibilityRule rule, CauHinh ch, BoiCanhKiemTra? bc = null)
        => rule.KiemTra(ch, bc ?? BoiCanh()).ToList();

    // ===================== R1 Socket =====================
    [Fact]
    public void R1_CungSocket_HopLe() => Assert.Empty(Chay(new R1_SocketRule(), CauHinhHopLe()));

    [Fact]
    public void R1_KhacSocket_LoiDo()
    {
        var ch = CauHinhHopLe();
        ch.CPU = Cpu(socket: "LGA1700", doi: "Core 13th");

        var kq = Assert.Single(Chay(new R1_SocketRule(), ch));
        Assert.Equal(MucDoLoi.Loi, kq.MucDo);
        Assert.Contains("LGA1700", kq.LyDo);
        Assert.True(kq.LienQuan("CPU") && kq.LienQuan("MAIN"));
    }

    [Fact]
    public void R1_ThieuMainboard_KhongKiemTra()
    {
        var ch = CauHinhHopLe();
        ch.Mainboard = null;
        Assert.Empty(Chay(new R1_SocketRule(), ch));
    }

    [Fact]
    public void R1_SocketChuaCoThongSo_CanhBao()
    {
        var ch = CauHinhHopLe();
        ch.CPU!.MaSocket = null;
        Assert.Equal(MucDoLoi.CanhBao, Assert.Single(Chay(new R1_SocketRule(), ch)).MucDo);
    }

    // ===================== R2 Chipset / BIOS =====================
    [Fact]
    public void R2_ChipsetHoTroDoiCPU_HopLe() => Assert.Empty(Chay(new R2_ChipsetBiosRule(), CauHinhHopLe()));

    [Fact]
    public void R2_ChipsetKhongHoTro_LoiDo()
    {
        var ch = CauHinhHopLe();
        ch.CPU = Cpu(doi: "Ryzen 5000");
        Assert.Equal(MucDoLoi.Loi, Assert.Single(Chay(new R2_ChipsetBiosRule(), ch)).MucDo);
    }

    [Fact]
    public void R2_CanCapNhatBios_CanhBaoVang()
    {
        var ch = CauHinhHopLe();
        ch.CPU = Cpu(doi: "Ryzen 9000");
        var kq = Assert.Single(Chay(new R2_ChipsetBiosRule(), ch));
        Assert.Equal(MucDoLoi.CanhBao, kq.MucDo);
        Assert.Contains("BIOS", kq.LyDo);
    }

    [Fact]
    public void R2_SocketDaSai_KhongBaoTrungVoiR1()
    {
        var ch = CauHinhHopLe();
        ch.CPU = Cpu(socket: "LGA1700", doi: "Core 13th");
        Assert.Empty(Chay(new R2_ChipsetBiosRule(), ch));
    }

    // ===================== R3 Loại RAM =====================
    [Fact]
    public void R3_DungDDR5_HopLe() => Assert.Empty(Chay(new R3_LoaiRamRule(), CauHinhHopLe()));

    [Fact]
    public void R3_RamDDR4TrenMainDDR5_LoiDo()
    {
        var ch = CauHinhHopLe();
        ch.RAMs = [Ram(LoaiRAM.DDR4)];
        Assert.Contains(Chay(new R3_LoaiRamRule(), ch), k => k.LaLoi() && k.LienQuan("MAIN"));
    }

    [Fact]
    public void R3_CpuChiHoTroDDR4_LoiDo()
    {
        var ch = CauHinhHopLe();
        ch.CPU = Cpu(socket: "AM4", ram: "DDR4");
        ch.Mainboard = null;
        var kq = Assert.Single(Chay(new R3_LoaiRamRule(), ch));
        Assert.True(kq.LaLoi() && kq.LienQuan("CPU"));
    }

    [Fact]
    public void R3_CpuHoTroCaHaiLoai_HopLe()
    {
        var ch = CauHinhHopLe();
        ch.CPU = Cpu(ram: "DDR4,DDR5");
        Assert.Empty(Chay(new R3_LoaiRamRule(), ch));
    }

    // ===================== R4 Khe & dung lượng RAM =====================
    [Fact]
    public void R4_DuKhe_HopLe() => Assert.Empty(Chay(new R4_KheVaDungLuongRamRule(), CauHinhHopLe()));

    [Fact]
    public void R4_VuotSoKhe_LoiDo()
    {
        var ch = CauHinhHopLe();
        ch.Mainboard = MainBoard(kheRam: 2);
        var r = Ram(thanh: 2);
        ch.RAMs = [r, r];     // 2 kit × 2 thanh = 4 thanh
        Assert.Contains(Chay(new R4_KheVaDungLuongRamRule(), ch), k => k.LaLoi() && k.LyDo.Contains("khe"));
    }

    [Fact]
    public void R4_VuotDungLuongToiDa_LoiDo()
    {
        var ch = CauHinhHopLe();
        ch.Mainboard = MainBoard(ramMax: 64);
        ch.RAMs = [Ram(gb: 96)];
        Assert.Contains(Chay(new R4_KheVaDungLuongRamRule(), ch), k => k.LaLoi() && k.LyDo.Contains("tối đa"));
    }

    [Fact]
    public void R4_TronHaiMauRam_CanhBao()
    {
        var ch = CauHinhHopLe();
        ch.RAMs = [Ram(thanh: 1, gb: 16), Ram(thanh: 1, gb: 16)];
        var kq = Assert.Single(Chay(new R4_KheVaDungLuongRamRule(), ch));
        Assert.Equal(MucDoLoi.CanhBao, kq.MucDo);
    }

    // ===================== R5 Nguồn =====================
    [Fact]
    public void R5_NguonDu_HopLe()
    {
        // (65 + 200 + 100) × 1,3 = 474,5 → 475W ≤ 650W
        Assert.Empty(Chay(new R5_CongSuatNguonRule(), CauHinhHopLe()));
    }

    [Fact]
    public void R5_NguonThieuCongSuat_LoiDo()
    {
        var ch = CauHinhHopLe();
        ch.VGA = Vga(tdp: 360);
        ch.PSU = Psu(w: 650);        // cần (65 + 360 + 100) × 1,3 = 683W
        var kq = Assert.Single(Chay(new R5_CongSuatNguonRule(), ch));
        Assert.True(kq.LaLoi());
        Assert.Contains("683W", kq.LyDo);
    }

    [Fact]
    public void R5_VuaDungNguong_HopLe()
    {
        var ch = CauHinhHopLe();
        ch.PSU = Psu(w: R5_CongSuatNguonRule.CongSuatCan(ch, 1.3m));
        Assert.Empty(Chay(new R5_CongSuatNguonRule(), ch));
    }

    [Fact]
    public void R5_ThieuDauPCIe_LoiDo()
    {
        var ch = CauHinhHopLe();
        ch.VGA = Vga(dauPhu: 2);
        ch.PSU = Psu(w: 1000, pcie: 1);
        Assert.Contains(Chay(new R5_CongSuatNguonRule(), ch), k => k.LaLoi() && k.LyDo.Contains("PCIe"));
    }

    [Fact]
    public void R5_HeSoDuPhongLayTuBoiCanh()
    {
        var ch = CauHinhHopLe();
        ch.PSU = Psu(w: 500);      // đủ với hệ số 1,3 (475W) nhưng thiếu với hệ số 1,5 (548W)
        Assert.Empty(Chay(new R5_CongSuatNguonRule(), ch));
        Assert.Single(Chay(new R5_CongSuatNguonRule(), ch, new BoiCanhKiemTra { HeSoDuPhongNguon = 1.5m }));
    }

    // ===================== R6 Case =====================
    [Fact]
    public void R6_VuaCase_HopLe() => Assert.Empty(Chay(new R6_KichThuocCaseRule(), CauHinhHopLe()));

    [Fact]
    public void R6_VgaQuaDai_LoiDo()
    {
        var ch = CauHinhHopLe();
        ch.VGA = Vga(dai: 358);
        ch.Case = Case(vgaMax: 330);
        Assert.Contains(Chay(new R6_KichThuocCaseRule(), ch), k => k.LaLoi() && k.LienQuan("VGA"));
    }

    [Fact]
    public void R6_MainboardATXTrongCaseITX_LoiDo()
    {
        var ch = CauHinhHopLe();
        ch.Case = Case(ff: FormFactor.ITX);
        Assert.Contains(Chay(new R6_KichThuocCaseRule(), ch), k => k.LaLoi() && k.LienQuan("MAIN"));
    }

    [Fact]
    public void R6_TanKhiQuaCao_LoiDo_TanNuocKhongXet()
    {
        var ch = CauHinhHopLe();
        ch.Case = Case(tanMax: 55);
        ch.TanNhiet = Tan(cao: 155);
        Assert.Contains(Chay(new R6_KichThuocCaseRule(), ch), k => k.LaLoi() && k.LienQuan("TANNHIET"));

        ch.TanNhiet = Tan(loai: LoaiTanNhiet.Nuoc, cao: 0);
        Assert.Empty(Chay(new R6_KichThuocCaseRule(), ch));
    }

    // ===================== R7 Tản nhiệt =====================
    [Fact]
    public void R7_TanHoTroSocket_HopLe() => Assert.Empty(Chay(new R7_TanNhietSocketRule(), CauHinhHopLe()));

    [Fact]
    public void R7_TanKhongHoTroSocket_CanhBao()
    {
        var ch = CauHinhHopLe();
        ch.TanNhiet = Tan(sockets: ["LGA1700", "LGA1851"]);
        var kq = Assert.Single(Chay(new R7_TanNhietSocketRule(), ch));
        Assert.Equal(MucDoLoi.CanhBao, kq.MucDo);
        Assert.Contains("AM5", kq.LyDo);
    }

    [Fact]
    public void R7_CpuKhongKemTanMaChuaChonTan_CanhBao()
    {
        var ch = CauHinhHopLe();
        ch.CPU = Cpu(kemTan: false);
        ch.TanNhiet = null;
        Assert.Equal(MucDoLoi.CanhBao, Assert.Single(Chay(new R7_TanNhietSocketRule(), ch)).MucDo);
    }

    [Fact]
    public void R7_CpuKemTan_KhongCanTanRoi()
    {
        var ch = CauHinhHopLe();
        ch.TanNhiet = null;
        Assert.Empty(Chay(new R7_TanNhietSocketRule(), ch));
    }

    [Fact]
    public void R7_TdpCpuVuotSucTan_CanhBao()
    {
        var ch = CauHinhHopLe();
        ch.CPU = Cpu(tdp: 170);
        ch.TanNhiet = Tan(tdpMax: 95);
        Assert.Contains(Chay(new R7_TanNhietSocketRule(), ch), k => k.LyDo.Contains("TDP"));
    }

    // ===================== R8 Lưu trữ =====================
    [Fact]
    public void R8_DuKhe_HopLe() => Assert.Empty(Chay(new R8_LuuTruRule(), CauHinhHopLe()));

    [Fact]
    public void R8_QuaNhieuOM2_CanhBao()
    {
        var ch = CauHinhHopLe();
        ch.OCungs = [OCung(), OCung(), OCung()];   // mainboard mẫu có 2 khe M.2
        var kq = Assert.Single(Chay(new R8_LuuTruRule(), ch));
        Assert.Equal(MucDoLoi.CanhBao, kq.MucDo);
        Assert.Contains("M.2", kq.LyDo);
    }

    [Fact]
    public void R8_QuaNhieuOSata_CanhBao()
    {
        var ch = CauHinhHopLe();
        ch.Mainboard = MainBoard(sata: 1);
        ch.OCungs = [OCung(GiaoTiepOCung.SATA), OCung(GiaoTiepOCung.SATA)];
        Assert.Contains(Chay(new R8_LuuTruRule(), ch), k => k.LyDo.Contains("SATA"));
    }

    // ===================== R9 Cân bằng =====================
    [Fact]
    public void R9_CanBang_HopLe() => Assert.Empty(Chay(new R9_CanBangRule(), CauHinhHopLe()));

    [Fact]
    public void R9_CpuYeuVgaManh_CanhBaoNghenCoChai()
    {
        var ch = CauHinhHopLe();
        ch.CPU = Cpu(diem: 1400);
        ch.VGA = Vga(diem: 11000);
        var kq = Assert.Single(Chay(new R9_CanBangRule(), ch));
        Assert.Contains("nghẽn", kq.LyDo);
    }

    [Fact]
    public void R9_KhongVgaVaCpuKhongIgpu_CanhBao()
    {
        var ch = CauHinhHopLe();
        ch.VGA = null;
        Assert.Contains("không xuất được hình", Assert.Single(Chay(new R9_CanBangRule(), ch)).LyDo);
    }

    [Fact]
    public void R9_CoIgpuNhungNhuCauCanVgaRoi_CanhBao()
    {
        var ch = CauHinhHopLe();
        ch.CPU = Cpu(igpu: true);
        ch.VGA = null;
        var bc = new BoiCanhKiemTra { HoSoNhuCau = new HoSoNhuCau { TenHoSo = "Chơi game AAA", CanVGARoi = true } };

        Assert.Empty(Chay(new R9_CanBangRule(), ch));                     // văn phòng: iGPU là đủ
        Assert.Contains("Chơi game AAA", Assert.Single(Chay(new R9_CanBangRule(), ch, bc)).LyDo);
    }
}
