namespace PCManagement.Application.Catalog.Dtos;

/// <summary>Dòng/thẻ linh kiện hiển thị ở danh mục.</summary>
public record LinhKienDto(
    string MaLK, string TenLK, string MaNhom, string TenHang,
    string? Anh, decimal GiaBan, int SoLuongTon, int BaoHanhThang,
    bool DaAn, DateTime NgayCapNhatGia)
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

/// <summary>Dữ liệu form thêm/sửa. ThongSo chứa thông số riêng theo nhóm (Socket, TDP, VRAM…).</summary>
public class LinhKienChiTietDto
{
    public string MaLK { get; set; } = "";
    public string MaNhom { get; set; } = "";
    public string MaHang { get; set; } = "";
    public string? PartNumber { get; set; }
    public string TenLK { get; set; } = "";
    public string? Anh { get; set; }
    public decimal GiaBan { get; set; }
    public decimal GiaNhap { get; set; }
    public int BaoHanhThang { get; set; } = 36;
    public int SoLuongTon { get; set; }
    public string? ThongSoKhac { get; set; }
    public bool DaAn { get; set; }
    public Dictionary<string, string> ThongSo { get; set; } = new();
}

public record LichSuGiaDto(DateTime NgayThayDoi, string LoaiGia, decimal GiaCu, decimal GiaMoi, string Nguon);
