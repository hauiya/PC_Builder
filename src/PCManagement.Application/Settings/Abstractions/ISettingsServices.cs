using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Enums;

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

/// <summary>Linh kiện mẫu mà các bản 2.x tự nạp vào CSDL. Từ V3, CSDL mới không còn dữ liệu này.</summary>
public interface IDuLieuMauService
{
    /// <summary>Số linh kiện mẫu còn nguyên như lúc nạp: chưa sửa và chưa có trong báo giá nào.</summary>
    Task<int> DemAsync(CancellationToken ct = default);
    /// <summary>Tự sao lưu, rồi xóa linh kiện mẫu còn nguyên và nhà phân phối mẫu chưa dùng. Thứ cửa hàng đã dùng thì giữ lại.</summary>
    Task<KetQuaXoaMau> XoaAsync(CancellationToken ct = default);
}

public interface IAuthService
{
    /// <summary>Đúng thì đặt phiên đăng nhập và trả về true. Sai tên / mật khẩu / tài khoản bị khóa → false.</summary>
    Task<bool> DangNhapAsync(string tenDangNhap, string matKhau, CancellationToken ct = default);
    void DangXuat();
    /// <summary>Hỏi CSDL xem người đang đăng nhập còn dùng tiếp được không, và có bao nhiêu người chờ mình cấp lại mật khẩu.</summary>
    Task<TinhTrangPhien> KiemTraPhienAsync(CancellationToken ct = default);
    Task DoiMatKhauAsync(string matKhauCu, string matKhauMoi, CancellationToken ct = default);
    /// <summary>Tài khoản đang đăng nhập còn dùng mật khẩu mặc định (admin123) không.</summary>
    Task<bool> DangDungMatKhauMacDinhAsync(CancellationToken ct = default);
    /// <summary>Nút "Quên mật khẩu" ở màn đăng nhập: báo cho Quản lý. Không cho biết tài khoản có tồn tại hay không.</summary>
    Task YeuCauCapLaiMatKhauAsync(string tenDangNhap, CancellationToken ct = default);

    // Quản lý và Chủ cửa hàng
    Task<IReadOnlyList<NguoiDungDto>> LayDanhSachAsync(CancellationToken ct = default);
    /// <summary>Quản lý chỉ thêm được Nhân viên; Chủ cửa hàng thêm được cả Quản lý.</summary>
    Task<string> ThemNguoiDungAsync(string tenDangNhap, string hoTen, string matKhau, VaiTro vaiTro, CancellationToken ct = default);
    /// <summary>Quản lý chỉ cấp lại được cho Nhân viên; Chủ cửa hàng cấp lại được cho mọi người.</summary>
    Task DatLaiMatKhauAsync(string maND, string matKhauMoi, CancellationToken ct = default);
    Task<bool> CoChuCuaHangAsync(CancellationToken ct = default);
    /// <summary>Chỉ dùng được khi cửa hàng chưa có Chủ cửa hàng.</summary>
    Task<string> TaoChuCuaHangAsync(string tenDangNhap, string hoTen, string matKhau, CancellationToken ct = default);
    /// <summary>Ném BusinessException nếu người đang đăng nhập không được khôi phục dữ liệu.</summary>
    Task YeuCauDuocKhoiPhucAsync(CancellationToken ct = default);

    // Chỉ Chủ cửa hàng
    Task SuaNguoiDungAsync(string maND, string hoTen, VaiTro vaiTro, CancellationToken ct = default);
    /// <summary>Khóa thì người đang dùng tài khoản đó bị đăng xuất, xem <see cref="KiemTraPhienAsync"/>.</summary>
    Task DatTrangThaiAsync(string maND, bool dangHoatDong, CancellationToken ct = default);
}
