using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Infrastructure.KetNoi;

namespace PCManagement.WPF.Services;

/// <summary>Tìm SQL Server qua registry, xem và bật dịch vụ bằng sc.exe, cài LocalDB bằng bộ cài của Microsoft trong thư mục CaiDat cạnh file exe.</summary>
public class SqlTrenMay : ISqlTrenMay
{
    private const int ScDaChaySan = 1056;
    private const int ScBiVoHieuHoa = 1058;
    private const int TuChoiCapQuyen = 1223;
    private static readonly string Sc = Path.Combine(Environment.SystemDirectory, "sc.exe");
    private static readonly string ThuMucCaiDat = Path.Combine(AppContext.BaseDirectory, "CaiDat");
    private static readonly string BoCaiLocalDb = Path.Combine(ThuMucCaiDat, "SqlLocalDB.msi");
    private static readonly string BoCaiVisualC = Path.Combine(ThuMucCaiDat, "VC_redist.x64.exe");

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
            throw new BusinessException(ex.NativeErrorCode == TuChoiCapQuyen
                ? "SQL Server đang tắt và Windows chưa được cấp quyền để bật. Mở lại phần mềm rồi bấm Yes khi Windows hỏi."
                : $"Không bật được SQL Server ({instance}): {ex.Message}", ex);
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

    public bool CoBoCaiLocalDb => File.Exists(BoCaiLocalDb);

    public async Task CaiLocalDbAsync(IProgress<string>? tienDo, CancellationToken ct)
    {
        // Bộ cài LocalDB không kèm Visual C++ Runtime; máy thiếu nó thì cài xong LocalDB vẫn không khởi động được
        if (!CoVisualC() && File.Exists(BoCaiVisualC))
        {
            tienDo?.Report("Đang cài Visual C++ Runtime. Khi Windows hỏi quyền, hãy bấm Yes.");
            await ChayBoCaiAsync("Visual C++ Runtime", BoCaiVisualC, ["/install", "/passive", "/norestart"], ct).ConfigureAwait(false);
        }
        tienDo?.Report("Đang cài SQL Server LocalDB. Khi Windows hỏi quyền, hãy bấm Yes.");
        await ChayBoCaiAsync("SQL Server LocalDB", Path.Combine(Environment.SystemDirectory, "msiexec.exe"),
            ["/i", BoCaiLocalDb, "/qb", "/norestart", "IACCEPTSQLLOCALDBLICENSETERMS=YES"], ct).ConfigureAwait(false);
    }

    /// <summary>LocalDB 2022 được dịch bằng Visual C++ 14.29 nên cần runtime từ bản đó trở lên.</summary>
    private static bool CoVisualC() => new[] { "vcruntime140_1.dll", "msvcp140.dll" }.All(ten =>
    {
        var file = Path.Combine(Environment.SystemDirectory, ten);
        if (!File.Exists(file)) return false;
        var v = FileVersionInfo.GetVersionInfo(file);
        return new Version(v.FileMajorPart, v.FileMinorPart) >= new Version(14, 29);
    });

    /// <summary>Không chạy bằng quyền quản trị ngay từ đầu: bộ cài tự xin quyền, nhờ vậy Windows hiện đúng tên Microsoft trong hộp hỏi.</summary>
    private static async Task ChayBoCaiAsync(string ten, string file, string[] thamSo, CancellationToken ct)
    {
        int ma;
        try
        {
            using var p = Process.Start(new ProcessStartInfo(file, thamSo))!;
            await p.WaitForExitAsync(ct).ConfigureAwait(false);
            ma = p.ExitCode;
        }
        catch (Win32Exception ex)
        {
            throw new BusinessException($"Windows không cho chạy bộ cài {ten}: {ex.Message}", ex);
        }
        switch (ma)
        {
            case 0 or 1638 or 1641 or 3010:   // xong; máy đã có bản mới hơn; xong nhưng cần khởi động lại máy
                return;
            case 1602:
                throw new BusinessException($"Bạn đã dừng việc cài {ten}. Mở lại phần mềm khi muốn cài.");
            case 1618:
                throw new BusinessException($"Chưa cài được {ten} vì Windows đang cài một chương trình khác. Chờ xong rồi mở lại phần mềm.");
            default:
                throw new BusinessException($"Không cài được {ten}, mã lỗi {ma}. Có thể tự chạy các file trong thư mục CaiDat rồi mở lại phần mềm.");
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
