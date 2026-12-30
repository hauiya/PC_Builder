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

namespace PCManagement.Infrastructure.GoCaiDat;

public class GoCaiDatService(IConfiguration config, IDbContextFactory<AppDbContext> factory, IBackupService saoLuu,
    string thuMucPhanMem, string thuMucRieng) : IGoCaiDatService
{
    public async Task<PhamViGoCaiDat> XemTruocAsync(CancellationToken ct = default)
    {
        var phamVi = new PhamViGoCaiDat(thuMucPhanMem, DonMay.FileCuaPhanMem(thuMucPhanMem).Count > 0, thuMucRieng, null, 0, 0, 0);
        if (CSDLTrenMayNay() is not { } csdl) return phamVi;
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
        if (CSDLTrenMayNay() is { } csdl)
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

    public bool XoaPhanMem()
    {
        var files = DonMay.FileCuaPhanMem(thuMucPhanMem);
        if (files.Count == 0) return false;
        var exe = Environment.ProcessPath ?? "";
        // exe đứng đầu: đó là file được nhả ra sau cùng
        var conLai = DonMay.XoaFile(thuMucPhanMem, files).OrderByDescending(f => f.Equals(exe, StringComparison.OrdinalIgnoreCase)).ToList();
        if (conLai.Count == 0) return true;
        // .NET bung các thư viện trong file exe ra %Temp%\.net\<tên exe>
        var bungExe = Path.Combine(Path.GetTempPath(), ".net", Path.GetFileNameWithoutExtension(exe));
        using var _ = Process.Start(DonMay.LenhDonNot(conLai, thuMucPhanMem, bungExe));
        return true;
    }

    /// <summary>null trên máy nhân viên, hoặc khi chuỗi kết nối trỏ sang máy khác: không bao giờ xóa CSDL của máy khác.</summary>
    private SqlConnectionStringBuilder? CSDLTrenMayNay()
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
