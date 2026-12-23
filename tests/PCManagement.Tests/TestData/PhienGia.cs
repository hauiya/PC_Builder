using PCManagement.Application.Common.Abstractions;
using PCManagement.Domain.Enums;

namespace PCManagement.Tests.TestData;

/// <summary>Phiên đăng nhập trong bộ nhớ cho test (giống NguoiDungHienTai của WPF).</summary>
public sealed class PhienGia : IPhienDangNhap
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
