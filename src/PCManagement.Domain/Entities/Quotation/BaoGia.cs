using PCManagement.Domain.Entities.Recommendation;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Enums;

namespace PCManagement.Domain.Entities.Quotation;

public class BaoGia
{
    public string MaBG { get; set; } = "";
    public string SoBaoGia { get; set; } = "";
    public string MaKH { get; set; } = "";
    public string MaND { get; set; } = "";
    public string? MaHoSo { get; set; }
    public MucCauHinh? MucCauHinh { get; set; }
    public DateTime NgayBaoGia { get; set; } = DateTime.Now;
    public DateTime HieuLucDen { get; set; }
    /// <summary>Ngày hết bảo hành – nhân viên tự nhập trên báo giá, có thể để trống.</summary>
    public DateTime? BaoHanhDen { get; set; }
    public decimal ChietKhau { get; set; }
    /// <summary>Phần trăm VAT.</summary>
    public decimal ThueVAT { get; set; }
    public decimal TongTien { get; set; }
    public TrangThaiBaoGia TrangThai { get; set; } = TrangThaiBaoGia.Nhap;
    public string? GhiChu { get; set; }
    /// <summary>Tăng 1 sau mỗi lần sửa. Dùng để phát hiện hai máy cùng sửa một bản ghi (concurrency token).</summary>
    public int PhienBan { get; set; }

    public KhachHang? KhachHang { get; set; }
    public NguoiDung? NguoiDung { get; set; }
    public HoSoNhuCau? HoSoNhuCau { get; set; }
    public ICollection<ChiTietBaoGia> ChiTietBaoGias { get; set; } = new List<ChiTietBaoGia>();

    /// <summary>Tổng = (Σ thành tiền − chiết khấu) × (1 + VAT%).</summary>
    public decimal TinhTongTien()
    {
        var tamTinh = ChiTietBaoGias.Sum(c => c.TinhThanhTien());
        var sauChietKhau = Math.Max(0, tamTinh - ChietKhau);
        return Math.Round(sauChietKhau * (1 + ThueVAT / 100m), 0);
    }
}
