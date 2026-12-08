using PCManagement.Domain.Enums;

namespace PCManagement.Application.Quotation.Dtos;

public class DongBaoGiaDto
{
    public string MaLK { get; set; } = "";
    public string TenLK { get; set; } = "";
    public string? Anh { get; set; }
    public int SoLuong { get; set; } = 1;
    public decimal DonGia { get; set; }
    public int BaoHanhThang { get; set; }
    public decimal ThanhTien => DonGia * SoLuong;
}

public class BaoGiaDto
{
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
    public DateTime HieuLucDen { get; set; } = DateTime.Now.AddDays(7);
    public decimal ChietKhau { get; set; }
    public decimal ThueVAT { get; set; }
    public TrangThaiBaoGia TrangThai { get; set; } = TrangThaiBaoGia.Nhap;
    public string? GhiChu { get; set; }
    public List<DongBaoGiaDto> Dong { get; set; } = new();

    public decimal TamTinh => Dong.Sum(d => d.ThanhTien);
    /// <summary>Tổng = (Σ thành tiền − chiết khấu) × (1 + VAT%).</summary>
    public decimal TongTien => Math.Round(Math.Max(0, TamTinh - ChietKhau) * (1 + ThueVAT / 100m), 0);
}

/// <summary>Thông tin cửa hàng in trên báo giá.</summary>
public record ThongTinCuaHangDto(string TenCuaHang, string DiaChi, string SoDienThoai, string? DuongDanLogo);
