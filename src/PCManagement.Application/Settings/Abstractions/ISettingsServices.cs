using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Settings.Dtos;

namespace PCManagement.Application.Settings.Abstractions;

public interface ICaiDatService
{
    Task<CaiDatCuaHangDto> LayAsync(CancellationToken ct = default);
    Task LuuAsync(CaiDatCuaHangDto dto, CancellationToken ct = default);
    /// <summary>Tên, địa chỉ, SĐT, đường dẫn logo để in trên báo giá.</summary>
    Task<ThongTinCuaHangDto> LayThongTinInAsync(CancellationToken ct = default);
}

public interface IDashboardService
{
    Task<DashboardDto> LayTongQuanAsync(CancellationToken ct = default);
}

/// <summary>
/// Sao lưu / khôi phục do ứng dụng tự làm: file .zip chứa toàn bộ dữ liệu (JSON) + thư mục ảnh.
/// Không dùng BACKUP DATABASE vì tài khoản dịch vụ SQL Server không ghi được vào thư mục người dùng chọn.
/// Cài đặt ở Infrastructure/Backup.
/// </summary>
public interface IBackupService
{
    Task<KetQuaSaoLuu> SaoLuuAsync(string thuMucDich, CancellationToken ct = default);
    /// <summary>Thay toàn bộ dữ liệu bằng bản sao lưu (1 transaction). Trước đó tự sao lưu dữ liệu hiện tại vào thư mục tự động.</summary>
    Task<KetQuaSaoLuu> KhoiPhucAsync(string fileSaoLuu, CancellationToken ct = default);
    /// <summary>Thư mục chứa các bản tự sao lưu trước khi khôi phục.</summary>
    string ThuMucTuDong { get; }
}

public interface IAuthService
{
    /// <summary>Đúng thì đặt phiên đăng nhập và trả về true. Sai tên / mật khẩu / tài khoản bị khóa → false.</summary>
    Task<bool> DangNhapAsync(string tenDangNhap, string matKhau, CancellationToken ct = default);
    void DangXuat();
    Task DoiMatKhauAsync(string matKhauCu, string matKhauMoi, CancellationToken ct = default);
    /// <summary>Tài khoản đang đăng nhập còn dùng mật khẩu mặc định (admin123) không.</summary>
    Task<bool> DangDungMatKhauMacDinhAsync(CancellationToken ct = default);

    // Chỉ Chủ cửa hàng
    Task<IReadOnlyList<NguoiDungDto>> LayDanhSachAsync(CancellationToken ct = default);
    Task<string> ThemNguoiDungAsync(string tenDangNhap, string hoTen, string matKhau, bool laChuCuaHang, CancellationToken ct = default);
    Task DatTrangThaiAsync(string maND, bool dangHoatDong, CancellationToken ct = default);
    Task DatLaiMatKhauAsync(string maND, string matKhauMoi, CancellationToken ct = default);
}
