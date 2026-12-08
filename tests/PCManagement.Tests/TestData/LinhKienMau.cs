using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;

namespace PCManagement.Tests.TestData;

/// <summary>Dựng nhanh linh kiện giả cho test quy tắc tương thích (chỉ điền thông số cần thiết).</summary>
public static class LinhKienMau
{
    private static int _dem;
    private static string Ma(string tienTo) => $"{tienTo}{Interlocked.Increment(ref _dem):000}";

    public static CPU Cpu(string socket = "AM5", string doi = "Ryzen 7000", int tdp = 65, bool igpu = false,
        bool kemTan = true, string ram = "DDR5", int diem = 3000)
        => new() { MaLK = Ma("CPU"), MaSocket = socket, DoiCPU = doi, TDP = tdp, CoIGPU = igpu, KemTanNhiet = kemTan, LoaiRAMHoTro = ram, DiemHieuNang = diem };

    public static Mainboard MainBoard(string socket = "AM5", string chipset = "B650", FormFactor ff = FormFactor.ATX,
        LoaiRAM ram = LoaiRAM.DDR5, int kheRam = 4, int ramMax = 192, int m2 = 2, int sata = 4)
        => new() { MaLK = Ma("MB"), MaSocket = socket, Chipset = chipset, FormFactor = ff, LoaiRAM = ram, SoKheRAM = kheRam, RAMToiDaGB = ramMax, SoKheM2 = m2, SoCongSATA = sata };

    public static RAM Ram(LoaiRAM loai = LoaiRAM.DDR5, int gb = 32, int thanh = 2, string? ma = null)
        => new() { MaLK = ma ?? Ma("RAM"), LoaiRAM = loai, DungLuongGB = gb, SoThanh = thanh };

    public static VGA Vga(int dai = 250, int tdp = 200, int dauPhu = 1, int diem = 4000)
        => new() { MaLK = Ma("VGA"), ChieuDaiMM = dai, TDP = tdp, SoDauNguonPhu = dauPhu, DiemHieuNang = diem };

    public static PSU Psu(int w = 650, int pcie = 2) => new() { MaLK = Ma("PSU"), CongSuatW = w, SoDauPCIe = pcie };

    public static CaseMayTinh Case(FormFactor ff = FormFactor.ATX, int vgaMax = 360, int tanMax = 165)
        => new() { MaLK = Ma("CASE"), FormFactorToiDa = ff, VGAToiDaMM = vgaMax, TanNhietToiDaMM = tanMax };

    public static TanNhiet Tan(LoaiTanNhiet loai = LoaiTanNhiet.Khi, int cao = 155, int tdpMax = 220, params string[] sockets)
    {
        var t = new TanNhiet { MaLK = Ma("TAN"), Loai = loai, ChieuCaoMM = cao, TDPToiDa = tdpMax };
        foreach (var s in sockets.Length > 0 ? sockets : ["AM4", "AM5", "LGA1700", "LGA1851"])
            t.TanNhietSockets.Add(new TanNhietSocket { MaLK = t.MaLK, MaSocket = s });
        return t;
    }

    public static OCung OCung(GiaoTiepOCung gt = GiaoTiepOCung.M2)
        => new() { MaLK = Ma("SSD"), GiaoTiep = gt, LoaiOCung = LoaiOCung.SSD, DungLuongGB = 1000 };

    /// <summary>Cấu hình AM5 đầy đủ, hợp lệ với mọi quy tắc – mỗi test chỉ sửa đúng chỗ cần kiểm tra.</summary>
    public static CauHinh CauHinhHopLe() => new()
    {
        CPU = Cpu(), Mainboard = MainBoard(), RAMs = [Ram()], VGA = Vga(), OCungs = [OCung()],
        PSU = Psu(), Case = Case(), TanNhiet = Tan(),
    };

    public static BoiCanhKiemTra BoiCanh(params ChipsetDoiCPU[] them) => new()
    {
        HeSoDuPhongNguon = 1.3m,
        ChipsetDoiCPUs =
        [
            new() { Chipset = "B650", DoiCPU = "Ryzen 7000" },
            new() { Chipset = "B650", DoiCPU = "Ryzen 9000", CanCapNhatBIOS = true },
            new() { Chipset = "B760", DoiCPU = "Core 13th" },
            .. them,
        ],
    };
}
