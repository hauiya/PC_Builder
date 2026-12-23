namespace PCManagement.Domain.Common;

/// <summary>Hằng số dùng chung. Mã nhóm khớp với dữ liệu bảng NhomLinhKien.</summary>
public static class MaNhomLinhKien
{
    public const string CPU = "CPU";
    public const string Mainboard = "MAIN";
    public const string RAM = "RAM";
    public const string VGA = "VGA";
    public const string OCung = "OCUNG";
    public const string PSU = "PSU";
    public const string Case = "CASE";
    public const string TanNhiet = "TANNHIET";
    public const string ManHinh = "MANHINH";
    public const string PhuKien = "PHUKIEN";

    /// <summary>Tiền tố mã linh kiện theo nhóm: CPU001, MB001, SSD001…</summary>
    public static string TienToMa(string maNhom) => maNhom switch
    {
        CPU => "CPU",
        Mainboard => "MB",
        RAM => "RAM",
        VGA => "VGA",
        OCung => "SSD",
        PSU => "PSU",
        Case => "CASE",
        TanNhiet => "TAN",
        ManHinh => "MH",
        PhuKien => "PK",
        _ => "LK",
    };
}

/// <summary>Khóa trong bảng CaiDat.</summary>
public static class KhoaCaiDat
{
    public const string TenCuaHang = "TenCuaHang";
    public const string DiaChi = "DiaChi";
    public const string SoDienThoai = "SoDienThoai";
    public const string Logo = "Logo";
    public const string TyLeCaoCap = "TyLeCaoCap";             // % phương án Nâng cấp đắt hơn Khuyến nghị (20–30), mặc định 30
    public const string HeSoDuPhongNguon = "HeSoDuPhongNguon"; // mặc định 1.3
    public const string ThueVAT = "ThueVAT";                   // %, mặc định 10
    public const string HieuLucBaoGiaNgay = "HieuLucBaoGiaNgay"; // mặc định 7
    public const string LanSaoLuuCuoi = "LanSaoLuuCuoi";         // thời điểm sao lưu gần nhất (ISO 8601)
    public const string DaGanAnhMau = "DaGanAnhMau";             // "1" = đã gắn ảnh cho linh kiện mẫu
}
