using PCManagement.Domain.Enums;

namespace PCManagement.Domain.Entities.HeThong;

public class NguoiDung
{
    public string MaND { get; set; } = "";
    public string TenDangNhap { get; set; } = "";
    /// <summary>SHA-256 dạng hex (64 ký tự).</summary>
    public string MatKhauHash { get; set; } = "";
    public string Salt { get; set; } = "";
    public string HoTen { get; set; } = "";
    public VaiTro VaiTro { get; set; } = VaiTro.NhanVien;
    public bool DangHoatDong { get; set; } = true;
    /// <summary>Lúc người này bấm "Quên mật khẩu". null khi không chờ cấp lại.</summary>
    public DateTime? YeuCauMatKhauLuc { get; set; }
}
