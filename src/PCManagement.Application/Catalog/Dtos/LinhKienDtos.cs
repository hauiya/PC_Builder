namespace PCManagement.Application.Catalog.Dtos;

/// <summary>Dòng/thẻ linh kiện hiển thị ở danh mục. Anh là đường dẫn đầy đủ để hiển thị (null nếu chưa có ảnh).</summary>
public record LinhKienDto(
    string MaLK, string TenLK, string MaNhom, string TenHang,
    string? Anh, decimal GiaBan, int SoLuongTon, int BaoHanhThang,
    bool DaAn, DateTime NgayCapNhatGia, string? TenNhom = null)
{
    public bool ConHang => SoLuongTon > 0;
}

/// <summary>Bộ lọc danh mục. Thuộc tính null = không lọc theo tiêu chí đó.</summary>
public class BoLocLinhKien
{
    public string? TuKhoa { get; set; }
    public string? MaNhom { get; set; }
    public string? MaHang { get; set; }
    public string? MaSocket { get; set; }
    public int? DungLuongGB { get; set; }
    public decimal? GiaTu { get; set; }
    public decimal? GiaDen { get; set; }
    public bool? ConHang { get; set; }
    public bool BaoGomDaAn { get; set; }
}

/// <summary>
/// Dữ liệu form thêm/sửa và màn chi tiết. ThongSo chứa thông số riêng theo nhóm,
/// khóa là tên trường trong <see cref="TruongThongSo"/> (MaSocket, TDP, VRAMGB…), giá trị dạng chuỗi.
/// </summary>
public class LinhKienChiTietDto
{
    public string MaLK { get; set; } = "";
    public string MaNhom { get; set; } = "";
    public string MaHang { get; set; } = "";
    public string? PartNumber { get; set; }
    public string TenLK { get; set; } = "";
    /// <summary>Tên file ảnh trong thư mục ảnh (lưu CSDL).</summary>
    public string? Anh { get; set; }
    public decimal GiaBan { get; set; }
    public decimal GiaNhap { get; set; }
    public int BaoHanhThang { get; set; } = 36;
    public int SoLuongTon { get; set; }
    public string? ThongSoKhac { get; set; }
    public bool DaAn { get; set; }
    public Dictionary<string, string> ThongSo { get; set; } = new();
    /// <summary>Phiên bản lúc mở form; khi lưu mà CSDL đã khác thì báo xung đột.</summary>
    public int PhienBan { get; set; }

    // Chỉ để hiển thị (service điền khi đọc)
    public string? AnhHienThi { get; set; }
    public string? TenHang { get; set; }
    public string? TenNhom { get; set; }
    public DateTime NgayCapNhatGia { get; set; }
}

public record LichSuGiaDto(DateTime NgayThayDoi, string LoaiGia, decimal GiaCu, decimal GiaMoi, string Nguon)
{
    public decimal ChenhLech => GiaMoi - GiaCu;
}

/// <summary>GoiY: gõ tự do nhưng có danh sách gợi ý, dùng cho thông số mà quy tắc tương thích so đúng từng chữ.</summary>
public enum KieuTruong { So, Chu, GoiY, LuaChon, CoKhong, NhieuLuaChon }

/// <summary>Mô tả 1 ô nhập thông số kỹ thuật của một nhóm (giao diện tự sinh form theo danh sách này).</summary>
public record TruongThongSo(string Khoa, string Nhan, KieuTruong Kieu,
    IReadOnlyList<string>? LuaChon = null, bool BatBuoc = true, string? DonVi = null);
