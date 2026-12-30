using System.Data.Common;
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.Infrastructure.Persistence;
using PCManagement.Infrastructure.Persistence.Seed;

namespace PCManagement.Infrastructure.GoCaiDat;

/// <param name="daChonVaiTro">Người dùng đã chọn máy này là máy chủ hay máy nhân viên chưa.</param>
public class GoCaiDatService(IConfiguration config, IDbContextFactory<AppDbContext> factory, IBackupService saoLuu,
    string thuMucPhanMem, string thuMucRieng, Func<bool> daChonVaiTro) : IGoCaiDatService
{
    /// <summary>File chưa xóa được ở <see cref="XoaPhanMem"/>. Danh sách file của gói lúc đó đã bị xóa nên phải nhớ lại.</summary>
    private IReadOnlyList<string> _conLai = [];

    public async Task<PhamViGoCaiDat> XemTruocAsync(CancellationToken ct = default)
    {
        var phamVi = new PhamViGoCaiDat(thuMucPhanMem, DonMay.FileCuaPhanMem(thuMucPhanMem).Count > 0, thuMucRieng, null, 0, 0, 0);
        if (await CSDLTrenMayNayAsync(ct) is not { } csdl) return phamVi;
        await using var db = await factory.CreateDbContextAsync(ct);
        return phamVi with
        {
            TenCSDL = csdl.InitialCatalog, SoLinhKien = await db.LinhKiens.CountAsync(ct),
            SoBaoGia = await db.BaoGias.CountAsync(ct), SoKhachHang = await db.KhachHangs.CountAsync(ct),
        };
    }

    public async Task<KetQuaGoCaiDat> XoaDuLieuAsync(string? thuMucSaoLuu, CancellationToken ct = default)
    {
        var chuaXoa = new List<string>();
        string? fileSaoLuu = null;
        if (await CSDLTrenMayNayAsync(ct) is { } csdl)
        {
            if (thuMucSaoLuu is not null)
            {
                if (DonMay.NamTrong(thuMucSaoLuu, thuMucPhanMem) || DonMay.NamTrong(thuMucSaoLuu, thuMucRieng))
                    throw new ValidationException("Thư mục này sắp bị xóa cùng phần mềm. Hãy chọn nơi khác để cất bản sao lưu, ví dụ ổ USB.");
                fileSaoLuu = (await saoLuu.SaoLuuAsync(thuMucSaoLuu, ct)).DuongDan;
            }
            await XoaCSDLAsync(csdl, chuaXoa, ct);
        }
        chuaXoa.AddRange(DonMay.XoaThuMucRieng(thuMucRieng));
        return new KetQuaGoCaiDat(fileSaoLuu, chuaXoa);
    }

    public IReadOnlyList<string> XoaPhanMem()
    {
        // exe đứng đầu: đó là file được nhả ra sau cùng
        _conLai = DonMay.XoaFile(thuMucPhanMem, DonMay.FileCuaPhanMem(thuMucPhanMem)).OrderByDescending(LaExe).ToList();
        // Phần mềm đang chạy nên luôn giữ exe và file dữ liệu; còn lại là bị chặn, ví dụ bởi phần mềm diệt virus
        return _conLai.Where(f => !LaExe(f) && Path.GetFileName(f) != TimGoiDuLieu.TenFile).ToList();
    }

    public void DonNotSauKhiDong()
    {
        if (_conLai.Count == 0) return;
        // .NET bung các thư viện trong file exe ra %Temp%\.net\<tên exe>
        var bungExe = Path.Combine(Path.GetTempPath(), ".net", Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? ""));
        using var _ = Process.Start(DonMay.LenhDonNot(_conLai, thuMucPhanMem, bungExe));
    }

    private static bool LaExe(string file) => file.Equals(Environment.ProcessPath, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// null trên máy nhân viên, hoặc khi chuỗi kết nối trỏ sang máy khác: không bao giờ xóa CSDL của máy khác.
    /// Chưa chọn vai trò thì phần mềm chưa tạo CSDL nào, trừ khi bản 2.x từng chạy ở đây: mở được mới tính là có.
    /// </summary>
    private async Task<SqlConnectionStringBuilder?> CSDLTrenMayNayAsync(CancellationToken ct)
    {
        var csdl = ChuoiKetNoiMayNay();
        if (csdl is null || daChonVaiTro()) return csdl;
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Database.CanConnectAsync(ct) ? csdl : null;
    }

    private SqlConnectionStringBuilder? ChuoiKetNoiMayNay()
    {
        if (config[KhoCauHinhKetNoi.KhoaKieu] == nameof(KieuKetNoi.MayNhanVien)) return null;
        var b = new SqlConnectionStringBuilder(config.GetConnectionString("Default") ?? DependencyInjection.ConnectionStringMacDinh);
        if (b.DataSource.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase)) return b;
        // "tcp:localhost,1433" hoặc ".\SQLEXPRESS" → chỉ lấy tên máy
        var may = b.DataSource[(b.DataSource.IndexOf(':') + 1)..].Split('\\', ',')[0].Trim();
        return TuDongKetNoi.LaMayNay(may) ? b : null;
    }

    private async Task XoaCSDLAsync(SqlConnectionStringBuilder csdl, List<string> chuaXoa, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        try
        {
            await db.Database.EnsureDeletedAsync(ct);   // ngắt mọi máy đang nối vào rồi xóa
        }
        catch (DbException ex)
        {
            throw new BusinessException($"Không xóa được cơ sở dữ liệu {csdl.InitialCatalog}: {LoiKetNoi.DienGiai(ex) ?? ex.Message} Chưa xóa gì khác.", ex);
        }
        if (!db.Database.IsSqlServer()) return;

        // Tài khoản SQL do 02_TaoTaiKhoanNhanVien.sql tạo cho máy nhân viên
        csdl.InitialCatalog = "master";
        try
        {
            await using var cn = new SqlConnection(csdl.ConnectionString);
            await cn.OpenAsync(ct);
            await using var lenh = new SqlCommand(
                $"IF SUSER_ID(N'{CauHinhKetNoi.TaiKhoanMacDinh}') IS NOT NULL DROP LOGIN [{CauHinhKetNoi.TaiKhoanMacDinh}]", cn);
            await lenh.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException)
        {
            chuaXoa.Add($"tài khoản SQL {CauHinhKetNoi.TaiKhoanMacDinh} (mục Security → Logins trong SSMS)");
        }
    }
}
