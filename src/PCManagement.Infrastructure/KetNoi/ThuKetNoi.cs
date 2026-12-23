using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Infrastructure.KetNoi;

public record KetQuaThuKetNoi(bool ThanhCong, string ThongBao);

/// <summary>Nút "Thử kết nối": mở kết nối thật bằng thông tin trên form, không ghi gì vào CSDL.</summary>
public static class ThuKetNoi
{
    public static async Task<KetQuaThuKetNoi> ThuAsync(CauHinhKetNoi c, CancellationToken ct = default)
    {
        if (c.TaoChuoiKetNoi() is not { } chuoi)
            return new(true, "Dùng dữ liệu trên máy này.");
        try
        {
            if (c.Kieu == KieuKetNoi.MayNhanVien)
            {
                await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(chuoi).Options);
                await DatabaseInitializer.KiemTraPhienBanAsync(db, ct).ConfigureAwait(false);
                return new(true, "Kết nối tới máy quản lý thành công.");
            }

            // Máy quản lý: CSDL có thể chưa được tạo, nên thử với CSDL hệ thống master
            var b = new SqlConnectionStringBuilder(chuoi) { InitialCatalog = "master" };
            await using var cn = new SqlConnection(b.ConnectionString);
            await cn.OpenAsync(ct).ConfigureAwait(false);
            return new(true, "Đã nối tới SQL Server trên máy này.");
        }
        catch (BusinessException ex)
        {
            return new(false, ex.Message);
        }
        catch (Exception ex) when (ex is DbException or InvalidOperationException)
        {
            return new(false, LoiKetNoi.DienGiai(ex) ?? ex.GetBaseException().Message);
        }
    }
}
