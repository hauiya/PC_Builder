using PCManagement.Application.Common.Abstractions;

namespace PCManagement.Tests.TestData;

/// <summary>Phiên đăng nhập trong bộ nhớ cho test (giống NguoiDungHienTai của WPF).</summary>
public sealed class PhienGia : IPhienDangNhap
{
    public bool DaDangNhap { get; private set; }
    public string MaND { get; private set; } = "";
    public string TenDangNhap { get; private set; } = "";
    public string HoTen { get; private set; } = "";
    public bool LaChuCuaHang { get; private set; }

    public void DatNguoiDung(string maND, string tenDangNhap, string hoTen, bool laChuCuaHang)
        => (MaND, TenDangNhap, HoTen, LaChuCuaHang, DaDangNhap) = (maND, tenDangNhap, hoTen, laChuCuaHang, true);

    public void Xoa() => (MaND, TenDangNhap, HoTen, LaChuCuaHang, DaDangNhap) = ("", "", "", false, false);
}
