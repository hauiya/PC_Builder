using PCManagement.Domain.Enums;

namespace PCManagement.Application.Common.Abstractions;

/// <summary>Người đang đăng nhập (dùng để ghi MaND vào BaoGia, LichSuGia, LanNhapFile).</summary>
public interface INguoiDungHienTai
{
    string MaND { get; }
    string HoTen { get; }
}

/// <summary>Phiên đăng nhập: AuthService đặt / xóa người dùng hiện tại. Cài đặt ở WPF (Singleton).</summary>
public interface IPhienDangNhap : INguoiDungHienTai
{
    bool DaDangNhap { get; }
    string TenDangNhap { get; }
    VaiTro VaiTro { get; }
    void DatNguoiDung(string maND, string tenDangNhap, string hoTen, VaiTro vaiTro);
    void Xoa();
}
