using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Infrastructure.KetNoi;

namespace PCManagement.WPF.Services;

/// <summary>Tìm SQL Server qua registry, xem và bật dịch vụ bằng sc.exe của Windows.</summary>
public class SqlTrenMay : ISqlTrenMay
{
    private const int ScDaChaySan = 1056;
    private const int ScBiVoHieuHoa = 1058;
    private static readonly string Sc = Path.Combine(Environment.SystemDirectory, "sc.exe");

    public bool CoLocalDb
    {
        get
        {
            using var goc = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions");
            return goc is not null && goc.GetSubKeyNames().Any(phienBan =>
            {
                using var k = goc.OpenSubKey(phienBan);
                return File.Exists(k?.GetValue("InstanceAPIPath") as string);
            });
        }
    }

    public IReadOnlyList<string> CacInstance()
    {
        using var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL");
        // Gỡ SQL Server không sạch thì tên còn trong registry nhưng dịch vụ đã mất
        return k?.GetValueNames().Where(t => t.Length > 0 && HoiDichVu(t) is not null).ToArray() ?? [];
    }

    public TrangThaiSql TrangThai(string instance)
    {
        // Tên trạng thái trong kết quả của sc.exe luôn là tiếng Anh, kể cả trên Windows tiếng Việt
        var kq = HoiDichVu(instance) ?? "";
        return kq.Contains("RUNNING") ? TrangThaiSql.DangChay
            : kq.Contains("STOPPED") ? TrangThaiSql.DaDung
            : TrangThaiSql.DangChuyen;
    }

    public async Task BatAsync(string instance, CancellationToken ct)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(Sc, $"start \"{TenDichVu(instance)}\"")
            {
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
            })!;
            await p.WaitForExitAsync(ct).ConfigureAwait(false);
            if (p.ExitCode is 0 or ScDaChaySan) return;
            throw new BusinessException(p.ExitCode == ScBiVoHieuHoa
                ? $"Dịch vụ SQL Server ({instance}) đang bị vô hiệu hóa. Mở services.msc, đổi Startup type của dịch vụ này sang Automatic rồi mở lại phần mềm."
                : $"Windows không bật được SQL Server ({instance}), mã lỗi {p.ExitCode}.");
        }
        catch (Win32Exception ex)
        {
            // Người dùng bấm No ở hộp thoại hỏi quyền
            throw new BusinessException("SQL Server đang tắt và Windows chưa được cấp quyền để bật. Mở lại phần mềm rồi bấm Yes khi Windows hỏi.", ex);
        }
    }

    public async Task<MucSanSang> KiemTraAsync(string chuoiKetNoi, CancellationToken ct)
    {
        // Hỏi qua master vì CSDL của phần mềm có thể chưa được tạo, hoặc đã có nhưng SQL Server chưa mở xong
        var b = new SqlConnectionStringBuilder(chuoiKetNoi);
        var csdl = b.InitialCatalog;
        b.InitialCatalog = "master";
        b.ConnectTimeout = 5;
        b.Pooling = false;
        try
        {
            await using var cn = new SqlConnection(b.ConnectionString);
            await cn.OpenAsync(ct).ConfigureAwait(false);
            await using var lenh = new SqlCommand("""
                SELECT (SELECT CAST(state AS int) FROM sys.databases WHERE name = @ten),
                       ISNULL(HAS_DBACCESS(@ten), 0),
                       ISNULL(HAS_PERMS_BY_NAME(NULL, NULL, 'CREATE ANY DATABASE'), 0)
                """, cn);
            lenh.Parameters.AddWithValue("@ten", csdl);
            await using var r = await lenh.ExecuteReaderAsync(ct).ConfigureAwait(false);
            await r.ReadAsync(ct).ConfigureAwait(false);
            int? trangThai = r.IsDBNull(0) ? null : r.GetInt32(0);
            return trangThai switch
            {
                null => r.GetInt32(2) == 1 ? MucSanSang.SanSang : MucSanSang.KhongDuQuyen,
                0 => r.GetInt32(1) == 1 ? MucSanSang.SanSang : MucSanSang.KhongDuQuyen,
                1 or 2 or 3 => MucSanSang.DangPhucHoi,   // RESTORING, RECOVERING, RECOVERY_PENDING
                _ => MucSanSang.SanSang,                 // SUSPECT, OFFLINE…: chờ cũng không khỏi, để bước mở CSDL báo đúng lỗi
            };
        }
        catch (SqlException ex) when (ex.Number is 18456 or 18452)
        {
            return MucSanSang.KhongDuQuyen;
        }
    }

    private static string TenDichVu(string instance)
        => instance.Equals("MSSQLSERVER", StringComparison.OrdinalIgnoreCase) ? instance : "MSSQL$" + instance;

    /// <summary>null nếu không có dịch vụ này.</summary>
    private static string? HoiDichVu(string instance)
    {
        using var p = Process.Start(new ProcessStartInfo(Sc, ["query", TenDichVu(instance)])
        {
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        })!;
        var kq = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return p.ExitCode == 0 ? kq : null;
    }
}
