namespace PCManagement.Domain.Enums;

public static class VaiTroMoRong
{
    public static string Ten(this VaiTro vaiTro) => vaiTro switch
    {
        VaiTro.ChuCuaHang => "Chủ cửa hàng",
        VaiTro.QuanLy => "Quản lý",
        _ => "Nhân viên",
    };

    /// <summary>Quản lý và Chủ cửa hàng: vào được Cài đặt, xem danh sách tài khoản, thêm và cấp lại mật khẩu cho nhân viên.</summary>
    public static bool TuQuanLyTroLen(this VaiTro vaiTro) => vaiTro is VaiTro.QuanLy or VaiTro.ChuCuaHang;
}
