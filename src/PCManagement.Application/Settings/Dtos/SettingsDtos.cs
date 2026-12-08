namespace PCManagement.Application.Settings.Dtos;

public class CaiDatCuaHangDto
{
    public string TenCuaHang { get; set; } = "";
    public string DiaChi { get; set; } = "";
    public string SoDienThoai { get; set; } = "";
    public string? Logo { get; set; }
    public decimal TyLeCaoCap { get; set; } = 30;
    public decimal HeSoDuPhongNguon { get; set; } = 1.3m;
    public decimal ThueVAT { get; set; } = 10;
    public int HieuLucBaoGiaNgay { get; set; } = 7;
}

public class DashboardDto
{
    public int SoLinhKien { get; init; }
    public int SoLinhKienHetHang { get; init; }
    public int SoBaoGiaTuanNay { get; init; }
    public decimal DoanhSoChotThangNay { get; init; }
    public int SoHoSoNhuCau { get; init; }
    public int SoLanDoiGia7Ngay { get; init; }
    /// <summary>Linh kiện nhập từ file NPP đang ẩn chờ bổ sung thông số.</summary>
    public int SoLinhKienChoBoSung { get; init; }
    /// <summary>Báo giá đã gửi khách, còn ≤ 2 ngày hiệu lực.</summary>
    public int SoBaoGiaSapHetHan { get; init; }
    public DateTime? LanSaoLuuCuoi { get; init; }
    public IReadOnlyList<string> LinhKienHetHang { get; init; } = [];
    public IReadOnlyList<BaoGiaGanDayDto> BaoGiaGanDay { get; init; } = [];
}

public record BaoGiaGanDayDto(string MaBG, string SoBaoGia, string TenKhachHang, decimal TongTien, string TrangThai, DateTime NgayBaoGia);

public record NguoiDungDto(string MaND, string TenDangNhap, string HoTen, bool LaChuCuaHang, bool DangHoatDong);

/// <summary>Kết quả sao lưu.</summary>
public record KetQuaSaoLuu(string DuongDan, long KichThuocByte, int SoBanGhi, int SoAnh);
