namespace PCManagement.Application.Common.Abstractions;

/// <summary>Người đang đăng nhập (dùng để ghi MaND vào BaoGia, LichSuGia, LanNhapFile).</summary>
public interface INguoiDungHienTai
{
    string MaND { get; }
    string HoTen { get; }
    bool LaChuCuaHang { get; }
}
