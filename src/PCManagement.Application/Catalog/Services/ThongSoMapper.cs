using System.Globalization;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Catalog.Services;

/// <summary>
/// Chuyển đổi giữa thông số dạng từ điển (form) và entity con (CPU, VGA…).
/// Thêm thông số mới cho một nhóm: thêm 1 dòng vào DinhNghia, 1 dòng trong TaoEntity và 1 dòng trong DocThongSo.
/// </summary>
public static class ThongSoMapper
{
    private static readonly string[] LoaiRam = [nameof(LoaiRAM.DDR4), nameof(LoaiRAM.DDR5)];
    private static readonly string[] FormFactors = Enum.GetNames<FormFactor>();

    /// <param name="chipsets">Bảng chipset ↔ đời CPU, lấy làm gợi ý vì quy tắc R2 so đúng chữ với bảng này.</param>
    public static IReadOnlyList<TruongThongSo> DinhNghia(string maNhom, IReadOnlyList<string> sockets,
        IReadOnlyList<ChipsetDoiCPU>? chipsets = null) => maNhom switch
    {
        MaNhomLinhKien.CPU =>
        [
            new("MaSocket", "Socket", KieuTruong.LuaChon, sockets),
            new("DoiCPU", "Đời CPU", KieuTruong.GoiY, GoiY(chipsets, c => c.DoiCPU)),
            new("SoNhan", "Số nhân", KieuTruong.So),
            new("SoLuongXuLy", "Số luồng", KieuTruong.So),
            new("TDP", "TDP", KieuTruong.So, DonVi: "W"),
            new("LoaiRAMHoTro", "RAM hỗ trợ", KieuTruong.LuaChon, ["DDR4", "DDR5", "DDR4,DDR5"]),
            new("DiemHieuNang", "Điểm hiệu năng", KieuTruong.So),
            new("CoIGPU", "Có GPU tích hợp", KieuTruong.CoKhong),
            new("KemTanNhiet", "Kèm tản nhiệt", KieuTruong.CoKhong),
        ],
        MaNhomLinhKien.Mainboard =>
        [
            new("MaSocket", "Socket", KieuTruong.LuaChon, sockets),
            new("Chipset", "Chipset", KieuTruong.GoiY, GoiY(chipsets, c => c.Chipset)),
            new("FormFactor", "Kích thước", KieuTruong.LuaChon, FormFactors),
            new("LoaiRAM", "Loại RAM", KieuTruong.LuaChon, LoaiRam),
            new("SoKheRAM", "Số khe RAM", KieuTruong.So),
            new("RAMToiDaGB", "RAM tối đa", KieuTruong.So, DonVi: "GB"),
            new("SoKheM2", "Số khe M.2", KieuTruong.So),
            new("SoCongSATA", "Số cổng SATA", KieuTruong.So),
        ],
        MaNhomLinhKien.RAM =>
        [
            new("LoaiRAM", "Loại RAM", KieuTruong.LuaChon, LoaiRam),
            new("DungLuongGB", "Tổng dung lượng", KieuTruong.So, DonVi: "GB"),
            new("SoThanh", "Số thanh", KieuTruong.So),
            new("BusMHz", "Bus", KieuTruong.So, DonVi: "MHz"),
        ],
        MaNhomLinhKien.VGA =>
        [
            new("VRAMGB", "VRAM", KieuTruong.So, DonVi: "GB"),
            new("ChieuDaiMM", "Chiều dài", KieuTruong.So, DonVi: "mm"),
            new("TDP", "TDP", KieuTruong.So, DonVi: "W"),
            new("SoDauNguonPhu", "Số đầu nguồn phụ", KieuTruong.So),
            new("DiemHieuNang", "Điểm hiệu năng", KieuTruong.So),
        ],
        MaNhomLinhKien.OCung =>
        [
            new("GiaoTiep", "Giao tiếp", KieuTruong.LuaChon, Enum.GetNames<GiaoTiepOCung>()),
            new("LoaiOCung", "Loại", KieuTruong.LuaChon, Enum.GetNames<LoaiOCung>()),
            new("DungLuongGB", "Dung lượng", KieuTruong.So, DonVi: "GB"),
        ],
        MaNhomLinhKien.PSU =>
        [
            new("CongSuatW", "Công suất", KieuTruong.So, DonVi: "W"),
            new("SoDauPCIe", "Số đầu PCIe", KieuTruong.So),
            new("ChuanHieuSuat", "Chuẩn hiệu suất", KieuTruong.Chu, BatBuoc: false),
        ],
        MaNhomLinhKien.Case =>
        [
            new("FormFactorToiDa", "Mainboard lớn nhất", KieuTruong.LuaChon, FormFactors),
            new("VGAToiDaMM", "VGA dài tối đa", KieuTruong.So, DonVi: "mm"),
            new("TanNhietToiDaMM", "Tản cao tối đa", KieuTruong.So, DonVi: "mm"),
        ],
        MaNhomLinhKien.TanNhiet =>
        [
            new("Loai", "Loại", KieuTruong.LuaChon, ["Khi", "Nuoc"]),
            new("ChieuCaoMM", "Chiều cao (tản nước = 0)", KieuTruong.So, DonVi: "mm"),
            new("TDPToiDa", "TDP tối đa", KieuTruong.So, DonVi: "W"),
            new("Sockets", "Socket hỗ trợ", KieuTruong.NhieuLuaChon, sockets),
        ],
        _ => [],
    };

    private static List<string> GoiY(IReadOnlyList<ChipsetDoiCPU>? chipsets, Func<ChipsetDoiCPU, string> cot)
        => (chipsets ?? []).Select(cot).Distinct().Order().ToList();

    /// <summary>Tạo entity đúng lớp con theo MaNhom từ dữ liệu form. Ném ValidationException nếu thông số sai.</summary>
    public static LinhKien TaoEntity(LinhKienChiTietDto dto)
    {
        var d = new Doc(dto.MaNhom, dto.ThongSo);
        LinhKien lk = dto.MaNhom switch
        {
            MaNhomLinhKien.CPU => new CPU
            {
                MaSocket = d.Chu("MaSocket"), DoiCPU = d.Chu("DoiCPU"), SoNhan = d.So("SoNhan"),
                SoLuongXuLy = d.So("SoLuongXuLy"), TDP = d.So("TDP"), LoaiRAMHoTro = d.Chu("LoaiRAMHoTro"),
                DiemHieuNang = d.So("DiemHieuNang"), CoIGPU = d.CoKhong("CoIGPU"), KemTanNhiet = d.CoKhong("KemTanNhiet"),
            },
            MaNhomLinhKien.Mainboard => new Mainboard
            {
                MaSocket = d.Chu("MaSocket"), Chipset = d.Chu("Chipset"), FormFactor = d.Enum<FormFactor>("FormFactor"),
                LoaiRAM = d.Enum<LoaiRAM>("LoaiRAM"), SoKheRAM = d.So("SoKheRAM"), RAMToiDaGB = d.So("RAMToiDaGB"),
                SoKheM2 = d.So("SoKheM2"), SoCongSATA = d.So("SoCongSATA"),
            },
            MaNhomLinhKien.RAM => new RAM
            {
                LoaiRAM = d.Enum<LoaiRAM>("LoaiRAM"), DungLuongGB = d.So("DungLuongGB"),
                SoThanh = d.So("SoThanh", toiThieu: 1), BusMHz = d.So("BusMHz"),
            },
            MaNhomLinhKien.VGA => new VGA
            {
                VRAMGB = d.So("VRAMGB"), ChieuDaiMM = d.So("ChieuDaiMM"), TDP = d.So("TDP"),
                SoDauNguonPhu = d.So("SoDauNguonPhu"), DiemHieuNang = d.So("DiemHieuNang"),
            },
            MaNhomLinhKien.OCung => new OCung
            {
                GiaoTiep = d.Enum<GiaoTiepOCung>("GiaoTiep"), LoaiOCung = d.Enum<LoaiOCung>("LoaiOCung"),
                DungLuongGB = d.So("DungLuongGB"),
            },
            MaNhomLinhKien.PSU => new PSU
            {
                CongSuatW = d.So("CongSuatW"), SoDauPCIe = d.So("SoDauPCIe"), ChuanHieuSuat = d.ChuTuyChon("ChuanHieuSuat"),
            },
            MaNhomLinhKien.Case => new CaseMayTinh
            {
                FormFactorToiDa = d.Enum<FormFactor>("FormFactorToiDa"), VGAToiDaMM = d.So("VGAToiDaMM"),
                TanNhietToiDaMM = d.So("TanNhietToiDaMM"),
            },
            MaNhomLinhKien.TanNhiet => TaoTanNhiet(dto.MaLK, d),
            _ => new LinhKien(),
        };

        lk.MaLK = dto.MaLK;
        lk.MaNhom = dto.MaNhom;
        lk.MaHang = dto.MaHang;
        lk.PartNumber = string.IsNullOrWhiteSpace(dto.PartNumber) ? null : dto.PartNumber.Trim();
        lk.TenLK = dto.TenLK.Trim();
        lk.Anh = string.IsNullOrWhiteSpace(dto.Anh) ? null : dto.Anh;
        lk.GiaBan = dto.GiaBan;
        lk.GiaNhap = dto.GiaNhap;
        lk.BaoHanhThang = dto.BaoHanhThang;
        lk.SoLuongTon = dto.SoLuongTon;
        lk.ThongSoKhac = string.IsNullOrWhiteSpace(dto.ThongSoKhac) ? null : dto.ThongSoKhac.Trim();
        lk.DaAn = dto.DaAn;
        return lk;
    }

    /// <summary>
    /// Tạo linh kiện đúng lớp con nhưng CHƯA có thông số (dùng khi nhập linh kiện mới từ file NPP).
    /// Thông số số = 0, socket = null; linh kiện phải được ẩn cho tới khi bổ sung thông số.
    /// </summary>
    public static LinhKien TaoRong(string maNhom) => maNhom switch
    {
        MaNhomLinhKien.CPU => new CPU { LoaiRAMHoTro = "DDR5" },
        MaNhomLinhKien.Mainboard => new Mainboard { FormFactor = FormFactor.ATX, LoaiRAM = LoaiRAM.DDR5 },
        MaNhomLinhKien.RAM => new RAM { LoaiRAM = LoaiRAM.DDR5, SoThanh = 1 },
        MaNhomLinhKien.VGA => new VGA(),
        MaNhomLinhKien.OCung => new OCung { GiaoTiep = GiaoTiepOCung.M2, LoaiOCung = LoaiOCung.SSD },
        MaNhomLinhKien.PSU => new PSU(),
        MaNhomLinhKien.Case => new CaseMayTinh { FormFactorToiDa = FormFactor.ATX },
        MaNhomLinhKien.TanNhiet => new TanNhiet { Loai = LoaiTanNhiet.Khi },
        _ => new LinhKien(),
    };

    /// <summary>Đọc thông số của entity con ra từ điển (để đổ vào form / màn chi tiết).</summary>
    public static Dictionary<string, string> DocThongSo(LinhKien lk)
    {
        static string S(int v) => v.ToString(CultureInfo.InvariantCulture);
        static string B(bool v) => v ? "true" : "false";

        return lk switch
        {
            CPU c => new()
            {
                ["MaSocket"] = c.MaSocket ?? "", ["DoiCPU"] = c.DoiCPU, ["SoNhan"] = S(c.SoNhan), ["SoLuongXuLy"] = S(c.SoLuongXuLy),
                ["TDP"] = S(c.TDP), ["LoaiRAMHoTro"] = c.LoaiRAMHoTro, ["DiemHieuNang"] = S(c.DiemHieuNang),
                ["CoIGPU"] = B(c.CoIGPU), ["KemTanNhiet"] = B(c.KemTanNhiet),
            },
            Mainboard m => new()
            {
                ["MaSocket"] = m.MaSocket ?? "", ["Chipset"] = m.Chipset, ["FormFactor"] = m.FormFactor.ToString(),
                ["LoaiRAM"] = m.LoaiRAM.ToString(), ["SoKheRAM"] = S(m.SoKheRAM), ["RAMToiDaGB"] = S(m.RAMToiDaGB),
                ["SoKheM2"] = S(m.SoKheM2), ["SoCongSATA"] = S(m.SoCongSATA),
            },
            RAM r => new()
            {
                ["LoaiRAM"] = r.LoaiRAM.ToString(), ["DungLuongGB"] = S(r.DungLuongGB), ["SoThanh"] = S(r.SoThanh),
                ["BusMHz"] = S(r.BusMHz),
            },
            VGA v => new()
            {
                ["VRAMGB"] = S(v.VRAMGB), ["ChieuDaiMM"] = S(v.ChieuDaiMM), ["TDP"] = S(v.TDP),
                ["SoDauNguonPhu"] = S(v.SoDauNguonPhu), ["DiemHieuNang"] = S(v.DiemHieuNang),
            },
            OCung o => new()
            {
                ["GiaoTiep"] = o.GiaoTiep.ToString(), ["LoaiOCung"] = o.LoaiOCung.ToString(), ["DungLuongGB"] = S(o.DungLuongGB),
            },
            PSU p => new()
            {
                ["CongSuatW"] = S(p.CongSuatW), ["SoDauPCIe"] = S(p.SoDauPCIe), ["ChuanHieuSuat"] = p.ChuanHieuSuat ?? "",
            },
            CaseMayTinh k => new()
            {
                ["FormFactorToiDa"] = k.FormFactorToiDa.ToString(), ["VGAToiDaMM"] = S(k.VGAToiDaMM),
                ["TanNhietToiDaMM"] = S(k.TanNhietToiDaMM),
            },
            TanNhiet t => new()
            {
                ["Loai"] = t.Loai.ToString(), ["ChieuCaoMM"] = S(t.ChieuCaoMM), ["TDPToiDa"] = S(t.TDPToiDa),
                ["Sockets"] = string.Join(",", t.TanNhietSockets.Select(s => s.MaSocket).OrderBy(s => s)),
            },
            _ => new(),
        };
    }

    private static TanNhiet TaoTanNhiet(string maLK, Doc d)
    {
        var t = new TanNhiet
        {
            Loai = d.Enum<LoaiTanNhiet>("Loai"), ChieuCaoMM = d.So("ChieuCaoMM"), TDPToiDa = d.So("TDPToiDa"),
        };
        var sockets = d.Chu("Sockets").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var s in sockets.Distinct())
        {
            t.TanNhietSockets.Add(new TanNhietSocket { MaLK = maLK, MaSocket = s });
        }
        return t;
    }

    /// <summary>Đọc và kiểm tra từng giá trị, báo lỗi bằng nhãn tiếng Việt của ô nhập.</summary>
    private sealed class Doc(string maNhom, IReadOnlyDictionary<string, string> giaTri)
    {
        private readonly IReadOnlyList<TruongThongSo> _truong = DinhNghia(maNhom, []);

        private string Nhan(string khoa) => _truong.FirstOrDefault(t => t.Khoa == khoa)?.Nhan ?? khoa;

        public string? ChuTuyChon(string khoa)
            => giaTri.TryGetValue(khoa, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;

        public string Chu(string khoa)
            => ChuTuyChon(khoa) ?? throw new ValidationException($"Chưa nhập \"{Nhan(khoa)}\".");

        public int So(string khoa, int toiThieu = 0)
        {
            var v = Chu(khoa);
            if (!int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var so))
                throw new ValidationException($"\"{Nhan(khoa)}\" phải là số nguyên.");
            if (so < toiThieu)
                throw new ValidationException($"\"{Nhan(khoa)}\" phải lớn hơn hoặc bằng {toiThieu}.");
            return so;
        }

        public bool CoKhong(string khoa)
            => ChuTuyChon(khoa) is { } v && (v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1");

        public T Enum<T>(string khoa) where T : struct, System.Enum
            => System.Enum.TryParse<T>(Chu(khoa), ignoreCase: true, out var kq) && System.Enum.IsDefined(kq)
                ? kq
                : throw new ValidationException($"Giá trị \"{Nhan(khoa)}\" không hợp lệ.");
    }
}
