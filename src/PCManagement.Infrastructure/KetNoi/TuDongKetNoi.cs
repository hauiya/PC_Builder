using System.Data.Common;
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using PCManagement.Application.Common.Exceptions;

namespace PCManagement.Infrastructure.KetNoi;

public enum TrangThaiSql
{
    DaDung,
    /// <summary>Đang bật hoặc đang tắt dở: chờ thêm.</summary>
    DangChuyen,
    DangChay,
}

public enum MucSanSang
{
    SanSang,
    /// <summary>SQL Server đã nhận kết nối nhưng CSDL chưa mở xong, thường gặp ngay sau khi bật máy.</summary>
    DangPhucHoi,
    /// <summary>Tài khoản Windows đang dùng không vào được CSDL này và cũng không được tạo CSDL mới.</summary>
    KhongDuQuyen,
}

/// <summary>SQL Server cài trên máy này. Bản WPF đọc registry và dịch vụ của Windows.</summary>
public interface ISqlTrenMay
{
    bool CoLocalDb { get; }
    /// <summary>Tên các instance có dịch vụ, ví dụ MSSQLSERVER (bản mặc định), SQLEXPRESS.</summary>
    IReadOnlyList<string> CacInstance();
    TrangThaiSql TrangThai(string instance);
    /// <summary>Bật dịch vụ, Windows sẽ hỏi quyền quản trị. Không bật được thì ném BusinessException.</summary>
    Task BatAsync(string instance, CancellationToken ct);
    /// <summary>Mở kết nối thật. Không nối được thì ném DbException.</summary>
    Task<MucSanSang> KiemTraAsync(string chuoiKetNoi, CancellationToken ct);
    /// <summary>Gói cài đặt có kèm bộ cài LocalDB không.</summary>
    bool CoBoCaiLocalDb { get; }
    /// <summary>Chạy bộ cài đi kèm, Windows sẽ hỏi quyền quản trị. Không cài được thì ném BusinessException.</summary>
    Task CaiLocalDbAsync(IProgress<string>? tienDo, CancellationToken ct);
}

/// <summary>
/// Chạy trước khi mở CSDL: tìm SQL Server trên máy này, bật nếu đang tắt, rồi chờ tới khi dùng được.
/// Máy chưa có SQL Server thì hỏi người dùng rồi cài LocalDB kèm trong gói.
/// Máy nhân viên và server ở máy khác thì không đụng tới.
/// </summary>
public class TuDongKetNoi(IConfiguration config, KhoCauHinhKetNoi kho, ISqlTrenMay may)
{
    private const string InstanceMacDinh = "MSSQLSERVER";
    /// <summary>
    /// Vài mili giây trước khi mở xong CSDL, SQL Server báo đã mở nhưng lại trả lời là không có quyền vào.
    /// Phải bị từ chối đủ số lần này, mỗi lần cách nhau <see cref="NghiGiuaHaiLan"/>, mới coi là thiếu quyền thật.
    /// </summary>
    private const int SoLanXacNhanThieuQuyen = 5;

    internal TimeSpan NghiGiuaHaiLan { get; init; } = TimeSpan.FromSeconds(1);
    /// <summary>Ngay sau khi bật máy, SQL Server có khi mất hơn 5 phút mới khởi động xong.</summary>
    internal TimeSpan ToiDaChoBat { get; init; } = TimeSpan.FromMinutes(15);
    /// <summary>Tính từ lúc dịch vụ báo đang chạy.</summary>
    internal TimeSpan ToiDaChoKetNoi { get; init; } = TimeSpan.FromMinutes(3);

    /// <param name="hoiCaiLocalDb">Hỏi người dùng có cài LocalDB không; tham số là lý do. null thì không mời cài.</param>
    public async Task ChuanBiAsync(IProgress<string>? tienDo = null, Func<string, Task<bool>>? hoiCaiLocalDb = null, CancellationToken ct = default)
    {
        if (config[KhoCauHinhKetNoi.KhoaKieu] == nameof(KieuKetNoi.MayNhanVien)) return;

        var chuoi = ChuoiKetNoi();
        var daCai = may.CacInstance();
        if (!chuoi.DataSource.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase))
        {
            if (TimInstance(chuoi.DataSource, daCai) is { } trongCauHinh)
                await ChoSanSangAsync(trongCauHinh, chuoi.ConnectionString, tienDo, ct).ConfigureAwait(false);
            return;
        }

        // Lần trước dùng server nào thì giữ server đó vì dữ liệu đang nằm ở đấy: máy có cài thêm LocalDB
        // hay SQL Server khác thì cũng không được lặng lẽ chuyển sang một CSDL trống.
        var cauHinh = kho.Doc();
        var lanTruoc = TimInstance(cauHinh.ServerMotMay, daCai);
        var localDb = chuoi.ConnectionString;
        if (lanTruoc is null && may.CoLocalDb)
        {
            await ChoSanSangAsync(null, localDb, tienDo, ct).ConfigureAwait(false);
            return;
        }

        BusinessException? loi = null;
        foreach (var ten in lanTruoc is null ? SapXep(daCai) : [lanTruoc])
        {
            chuoi.DataSource = TenServer(ten);
            try
            {
                await ChoSanSangAsync(ten, chuoi.ConnectionString, tienDo, ct).ConfigureAwait(false);
            }
            catch (BusinessException ex)
            {
                loi ??= ex;
                continue;
            }
            config["ConnectionStrings:Default"] = chuoi.ConnectionString;
            if (lanTruoc is null) GhiNho(cauHinh with { ServerMotMay = chuoi.DataSource });
            return;
        }

        // Dữ liệu đang nằm ở server cũ mà server đó hỏng thì phải báo lỗi, không mời cài: LocalDB mới sẽ là một CSDL trống.
        if (lanTruoc is null && may.CoBoCaiLocalDb && hoiCaiLocalDb is not null
            && await hoiCaiLocalDb(loi?.Message ?? "Máy này chưa có SQL Server.").ConfigureAwait(false))
        {
            await may.CaiLocalDbAsync(tienDo, ct).ConfigureAwait(false);
            if (!may.CoLocalDb) throw new BusinessException("Đã chạy bộ cài nhưng máy vẫn chưa có LocalDB. Hãy khởi động lại máy rồi mở lại phần mềm.");
            await ChoSanSangAsync(null, localDb, tienDo, ct).ConfigureAwait(false);
            return;
        }
        throw loi ?? new BusinessException(
            "Máy này chưa có SQL Server. Hãy cài một bản bất kỳ, ví dụ LocalDB hoặc Express (miễn phí, của Microsoft), rồi mở lại phần mềm. "
            + "Nếu dữ liệu nằm ở máy khác, chọn \"Máy nhân viên\".");
    }

    /// <summary>
    /// Tên điền sẵn khi chọn "Máy chủ, cho máy nhân viên cùng Wi-Fi nối vào": server đã chọn lần trước, chưa chọn thì server đang chứa dữ liệu,
    /// rồi tới bản đầu tiên tìm thấy. Rỗng khi máy này không có bản nào cho máy khác nối vào (LocalDB không tính).
    /// </summary>
    public string TenServerGoiY()
    {
        var cauHinh = kho.Doc();
        if (cauHinh.TenServer.Length > 0) return cauHinh.TenServer;
        var daCai = may.CacInstance();
        var ten = TimInstance(ServerDangDung(), daCai) ?? TimInstance(cauHinh.ServerMotMay, daCai) ?? SapXep(daCai).FirstOrDefault();
        return ten is null ? "" : TenServer(ten);
    }

    private string? ServerDangDung()
    {
        try
        {
            return ChuoiKetNoi().DataSource;
        }
        catch (ArgumentException)
        {
            return null;   // chuỗi kết nối trong appsettings gõ sai: vẫn tìm được SQL Server bằng các cách còn lại
        }
    }

    private SqlConnectionStringBuilder ChuoiKetNoi() => new(config.GetConnectionString("Default") ?? DependencyInjection.ConnectionStringMacDinh);

    private static string TenServer(string instance)
        => instance.Equals(InstanceMacDinh, StringComparison.OrdinalIgnoreCase) ? "localhost" : $@".\{instance}";

    /// <param name="instance">null là LocalDB: không có dịch vụ Windows, SqlClient tự bật khi kết nối. Lần bật đầu tiên có thể lâu hơn thời gian chờ của một lần kết nối.</param>
    private async Task ChoSanSangAsync(string? instance, string chuoi, IProgress<string>? tienDo, CancellationToken ct)
    {
        var ten = instance ?? "LocalDB";
        tienDo?.Report("Đang kết nối SQL Server…");
        var daBat = false;
        var lanThieuQuyen = 0;
        var dongHo = Stopwatch.StartNew();
        TimeSpan? chayTu = null;
        while (true)
        {
            Exception? loi = null;
            try
            {
                switch (await may.KiemTraAsync(chuoi, ct).ConfigureAwait(false))
                {
                    case MucSanSang.SanSang:
                        return;
                    case MucSanSang.KhongDuQuyen:
                        if (++lanThieuQuyen < SoLanXacNhanThieuQuyen) break;
                        throw new BusinessException($"SQL Server trên máy này ({ten}) không cho tài khoản Windows đang dùng mở hoặc tạo cơ sở dữ liệu. "
                            + "Hãy đăng nhập Windows bằng tài khoản đã cài SQL Server, hoặc nhờ người quản trị cấp quyền.");
                }
            }
            catch (DbException ex)
            {
                loi = ex;   // chưa nhận kết nối: xem dịch vụ đang thế nào rồi thử lại
            }

            switch (instance is null ? TrangThaiSql.DangChay : may.TrangThai(instance))
            {
                case TrangThaiSql.DaDung when !daBat:
                    tienDo?.Report("Đang bật SQL Server. Nếu Windows hỏi quyền, hãy bấm Yes.");
                    await may.BatAsync(instance!, ct).ConfigureAwait(false);
                    daBat = true;
                    break;
                case TrangThaiSql.DaDung:
                    throw new BusinessException($"SQL Server ({ten}) vừa bật đã tự tắt. Hãy khởi động lại máy rồi mở lại phần mềm.", loi);
                case TrangThaiSql.DangChuyen when dongHo.Elapsed > ToiDaChoBat:
                    throw new BusinessException($"SQL Server ({ten}) khởi động quá lâu. Hãy khởi động lại máy rồi mở lại phần mềm.", loi);
                case TrangThaiSql.DangChuyen:
                    tienDo?.Report("SQL Server đang khởi động. Nếu vừa bật máy, việc này có thể mất vài phút…");
                    break;
                default:
                    chayTu ??= dongHo.Elapsed;
                    if (dongHo.Elapsed - chayTu > ToiDaChoKetNoi)
                        throw new BusinessException($"SQL Server ({ten}) đang chạy nhưng chưa mở được cơ sở dữ liệu. {loi?.Message}".TrimEnd(), loi);
                    tienDo?.Report("Đang chờ SQL Server mở cơ sở dữ liệu…");
                    break;
            }
            await Task.Delay(NghiGiuaHaiLan, ct).ConfigureAwait(false);
        }
    }

    /// <summary>Server đang bật đứng trước để khỏi phải xin quyền bật, sau đó tới bản mặc định rồi SQLEXPRESS.</summary>
    private IEnumerable<string> SapXep(IReadOnlyList<string> daCai) => daCai
        .OrderBy(t => may.TrangThai(t) == TrangThaiSql.DaDung)
        .ThenBy(t => t.ToUpperInvariant() switch { InstanceMacDinh => 0, "SQLEXPRESS" => 1, _ => 2 })
        .ThenBy(t => t, StringComparer.OrdinalIgnoreCase);

    private void GhiNho(CauHinhKetNoi c)
    {
        try
        {
            kho.Ghi(c);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Không ghi được thì lần mở sau tự tìm lại.
        }
    }

    internal static bool LaMayNay(string tenMay)
        => new[] { ".", "(local)", "localhost", "127.0.0.1", Environment.MachineName }.Contains(tenMay, StringComparer.OrdinalIgnoreCase);

    /// <summary>Instance trên máy này mà DataSource trỏ tới. null nếu là máy khác, có ghi cổng, hoặc chưa cài.</summary>
    private static string? TimInstance(string? dataSource, IReadOnlyList<string> daCai)
    {
        var phan = (dataSource ?? "").Split('\\', 2, StringSplitOptions.TrimEntries);
        if (!LaMayNay(phan[0])) return null;
        var ten = phan.Length == 2 ? phan[1] : InstanceMacDinh;
        return daCai.FirstOrDefault(i => i.Equals(ten, StringComparison.OrdinalIgnoreCase));
    }
}
