namespace PCManagement.Domain.Entities.Catalog;

/// <summary>
/// Lớp cha của mọi linh kiện (kế thừa TPT). Màn hình và phụ kiện dùng trực tiếp lớp này.
/// </summary>
public class LinhKien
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
    public DateTime NgayCapNhatGia { get; set; } = DateTime.Now;
    public DateTime NgayTao { get; set; } = DateTime.Now;
    /// <summary>Tăng 1 sau mỗi lần sửa. Dùng để phát hiện hai máy cùng sửa một bản ghi (concurrency token).</summary>
    public int PhienBan { get; set; }

    public NhomLinhKien? NhomLinhKien { get; set; }
    public Hang? Hang { get; set; }
    public ICollection<LichSuGia> LichSuGias { get; set; } = new List<LichSuGia>();

    public bool ConHang => SoLuongTon > 0;
}
