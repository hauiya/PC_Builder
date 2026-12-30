using PCManagement.Domain.Enums;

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
    /// <summary>CSDL mới chưa có tên cửa hàng để in trên báo giá.</summary>
    public bool ChuaCoTenCuaHang { get; init; }
    public IReadOnlyList<string> LinhKienHetHang { get; init; } = [];
    public IReadOnlyList<BaoGiaGanDayDto> BaoGiaGanDay { get; init; } = [];
}

public record BaoGiaGanDayDto(string MaBG, string SoBaoGia, string TenKhachHang, decimal TongTien, string TrangThai, DateTime NgayBaoGia);

/// <param name="LaToi">Tài khoản của chính người đang đăng nhập.</param>
/// <param name="DuocCapMatKhau">Người đang đăng nhập được cấp lại mật khẩu cho tài khoản này không.</param>
public record NguoiDungDto(string MaND, string TenDangNhap, string HoTen, VaiTro VaiTro, bool DangHoatDong, DateTime? YeuCauMatKhauLuc, bool LaToi, bool DuocCapMatKhau)
{
    public string TenVaiTro => VaiTro.Ten();
    public bool DangChoMatKhau => DangHoatDong && YeuCauMatKhauLuc is not null;
}

/// <param name="LyDoDangXuat">Khác null thì phải đăng xuất ngay: tài khoản bị khóa, bị xóa hoặc bị đổi quyền.</param>
/// <param name="SoYeuCauMatKhau">Số người đang chờ người này cấp lại mật khẩu.</param>
public record TinhTrangPhien(string? LyDoDangXuat, int SoYeuCauMatKhau);

public record KetQuaNapNhanh(int SoLinhKien, int SoAnh, int SoNhaPhanPhoi);

/// <param name="TuBanCu">Do bản 2.x tự nạp chứ không phải người dùng bấm nạp nhanh.</param>
public record LinhKienCoSan(int SoLuong, bool TuBanCu);

/// <param name="GiuLai">Linh kiện có sẵn mà cửa hàng đã sửa hoặc đã đưa vào báo giá nên không xóa.</param>
/// <param name="FileSaoLuu">Bản sao lưu làm ngay trước khi xóa.</param>
public record KetQuaXoaCoSan(int DaXoa, int GiuLai, string FileSaoLuu);

/// <param name="TenCSDL">CSDL sẽ bị xóa. null trên máy nhân viên, hoặc khi CSDL nằm ở máy khác.</param>
/// <param name="BietFilePhanMem">false khi chạy từ mã nguồn: thư mục phần mềm được giữ lại.</param>
public record PhamViGoCaiDat(string ThuMucPhanMem, bool BietFilePhanMem, string ThuMucRieng, string? TenCSDL, int SoLinhKien, int SoBaoGia, int SoKhachHang);

/// <param name="ChuaXoaDuoc">Thứ còn sót và phải tự xóa tay, ví dụ file đang mở ở chương trình khác.</param>
public record KetQuaGoCaiDat(string? FileSaoLuu, IReadOnlyList<string> ChuaXoaDuoc);

/// <summary>Kết quả sao lưu.</summary>
public record KetQuaSaoLuu(string DuongDan, long KichThuocByte, int SoBanGhi, int SoAnh);
