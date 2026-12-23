using PCManagement.Application.Common.Abstractions;
using PCManagement.Domain.Enums;

namespace PCManagement.WPF.Services;

/// <summary>Phiên đăng nhập của ứng dụng (Singleton). AuthService đặt khi đăng nhập, xóa khi đăng xuất.</summary>
public class NguoiDungHienTai : IPhienDangNhap
{
    public bool DaDangNhap { get; private set; }
    public string MaND { get; private set; } = "";
    public string TenDangNhap { get; private set; } = "";
    public string HoTen { get; private set; } = "";
    public VaiTro VaiTro { get; private set; }

    public void DatNguoiDung(string maND, string tenDangNhap, string hoTen, VaiTro vaiTro)
        => (MaND, TenDangNhap, HoTen, VaiTro, DaDangNhap) = (maND, tenDangNhap, hoTen, vaiTro, true);

    public void Xoa() => (MaND, TenDangNhap, HoTen, VaiTro, DaDangNhap) = ("", "", "", VaiTro.NhanVien, false);
}
