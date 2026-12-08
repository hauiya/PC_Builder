using PCManagement.Application.Common.Abstractions;

namespace PCManagement.WPF.Services;

/// <summary>
/// GĐ1: tạm cố định tài khoản admin (ND001) để các module ghi được MaND.
/// GĐ7: AuthService sẽ gọi DatNguoiDung(...) sau khi đăng nhập.
/// </summary>
public class NguoiDungHienTai : INguoiDungHienTai
{
    public string MaND { get; private set; } = "ND001";
    public string HoTen { get; private set; } = "Chủ cửa hàng";
    public bool LaChuCuaHang { get; private set; } = true;

    public void DatNguoiDung(string maND, string hoTen, bool laChuCuaHang)
        => (MaND, HoTen, LaChuCuaHang) = (maND, hoTen, laChuCuaHang);
}
