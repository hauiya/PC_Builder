using System.Data.Common;
using Microsoft.Data.SqlClient;

namespace PCManagement.Infrastructure.KetNoi;

/// <summary>Đổi lỗi SQL Server thành câu tiếng Việt cho biết cần kiểm tra gì.</summary>
public static class LoiKetNoi
{
    private static SqlException? TimLoiSql(Exception ex)
    {
        for (Exception? e = ex; e is not null; e = e.InnerException)
            if (e is SqlException s) return s;
        return null;
    }

    /// <summary>Trùng khóa chính (2627) hoặc chỉ mục duy nhất (2601).</summary>
    public static bool LaTrungKhoa(Exception ex) => TimLoiSql(ex)?.Number is 2627 or 2601;

    public static bool LaTrungKhoaChinh(Exception ex) => TimLoiSql(ex)?.Number is 2627;

    /// <summary>null nếu không phải lỗi kết nối / đăng nhập SQL Server.</summary>
    public static string? DienGiai(Exception ex)
    {
        if (TimLoiSql(ex) is not { } s) return null;
        return s.Number switch
        {
            18456 => "Máy chủ không nhận tài khoản hoặc mật khẩu SQL. Trên máy chủ, kiểm tra đã chạy file 02_TaoTaiKhoanNhanVien.sql, đã bật \"SQL Server and Windows Authentication mode\" và đã khởi động lại SQL Server.",
            4060 => "Đã nối tới SQL Server nhưng chưa mở được cơ sở dữ liệu. Hãy mở phần mềm trên máy chủ một lần, và cấp quyền cho tài khoản này trên cơ sở dữ liệu đó.",
            229 or 230 or 262 => "Tài khoản SQL không đủ quyền cho thao tác này. Hãy chạy lại file database/02_TaoTaiKhoanNhanVien.sql trên máy chủ.",
            // Lỗi tầng mạng: Class 20 trở lên là mất kết nối, -2 là hết thời gian chờ
            _ when s.Class >= 20 || s.Number is -2 or -1 or 2 or 53 or 11001 =>
                "Không nối được tới SQL Server. Kiểm tra: máy chủ đang bật và cùng Wi-Fi, địa chỉ IP đúng, SQL Server đã bật TCP/IP đúng cổng đã nhập (thường là 1433) và tường lửa đã cho phép.",
            _ => null,
        };
    }
}
