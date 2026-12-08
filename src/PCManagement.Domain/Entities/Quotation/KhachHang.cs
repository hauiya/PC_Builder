namespace PCManagement.Domain.Entities.Quotation;

public class KhachHang
{
    public string MaKH { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }
    public string? DiaChi { get; set; }

    public ICollection<BaoGia> BaoGias { get; set; } = new List<BaoGia>();
}
