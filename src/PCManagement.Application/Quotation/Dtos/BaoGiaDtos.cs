using PCManagement.Domain.Enums;

namespace PCManagement.Application.Quotation.Dtos;

public class DongBaoGiaDto
{
    public string MaLK { get; set; } = "";
    public string TenLK { get; set; } = "";
    /// <summary>Đường dẫn đầy đủ của ảnh (để hiển thị / in), null nếu không có.</summary>
    public string? Anh { get; set; }
    public int SoLuong { get; set; } = 1;
    public decimal DonGia { get; set; }
    public int BaoHanhThang { get; set; }
    public decimal ThanhTien => DonGia * SoLuong;
}

public class BaoGiaDto
{
    /// <summary>Trống = báo giá mới chưa lưu.</summary>
    public string MaBG { get; set; } = "";
    public string SoBaoGia { get; set; } = "";
    public string? MaKH { get; set; }
    public string TenKhachHang { get; set; } = "";
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }
    public string? DiaChi { get; set; }
    public string? MaHoSo { get; set; }
    public MucCauHinh? MucCauHinh { get; set; }
    public DateTime NgayBaoGia { get; set; } = DateTime.Now;
    public DateTime HieuLucDen { get; set; } = DateTime.Today.AddDays(7);
    /// <summary>Bảo hành đến (nhân viên tự nhập, mặc định để trống).</summary>
    public DateTime? BaoHanhDen { get; set; }
    public decimal ChietKhau { get; set; }
    /// <summary>% VAT.</summary>
    public decimal ThueVAT { get; set; }
    public TrangThaiBaoGia TrangThai { get; set; } = TrangThaiBaoGia.Nhap;
    public string? GhiChu { get; set; }
    public string? NguoiLap { get; set; }
    /// <summary>Phiên bản lúc mở báo giá; khi lưu mà CSDL đã khác thì báo xung đột.</summary>
    public int PhienBan { get; set; }
    public List<DongBaoGiaDto> Dong { get; set; } = new();

    public decimal TamTinh => Dong.Sum(d => d.ThanhTien);
    public decimal SauChietKhau => Math.Max(0, TamTinh - ChietKhau);
    public decimal TienVAT => Math.Round(SauChietKhau * ThueVAT / 100m, 0);
    /// <summary>Tổng = (Σ thành tiền − chiết khấu) × (1 + VAT%).</summary>
    public decimal TongTien => SauChietKhau + TienVAT;
    public bool HetHieuLuc => HieuLucDen.Date < DateTime.Today;
    public bool SuaDuoc => TrangThai is TrangThaiBaoGia.Nhap or TrangThaiBaoGia.DaGui;
}

/// <summary>Thông tin cửa hàng in trên báo giá.</summary>
public record ThongTinCuaHangDto(string TenCuaHang, string DiaChi, string SoDienThoai, string? DuongDanLogo);

public record KhachHangDto(string MaKH, string HoTen, string? SoDienThoai, string? Email, string? DiaChi);

public static class TrangThaiBaoGiaText
{
    public static string Ten(TrangThaiBaoGia t) => t switch
    {
        TrangThaiBaoGia.Nhap => "Nháp",
        TrangThaiBaoGia.DaGui => "Đã gửi khách",
        TrangThaiBaoGia.DaChot => "Khách đã chốt",
        _ => "Đã hủy",
    };

    public static string Ten(MucCauHinh? m) => m switch
    {
        MucCauHinh.ToiThieu => "Tối thiểu",
        MucCauHinh.KhuyenNghi => "Khuyến nghị",
        MucCauHinh.CaoCap => "Nâng cấp",
        MucCauHinh.ThuCong => "Ghép thủ công",
        _ => "",
    };
}
