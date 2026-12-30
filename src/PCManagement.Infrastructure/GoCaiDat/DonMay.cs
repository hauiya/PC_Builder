using System.Diagnostics;

namespace PCManagement.Infrastructure.GoCaiDat;

/// <summary>
/// Xóa file của phần mềm khỏi máy. Chỉ xóa đúng file phần mềm tạo ra, và chỉ xóa thư mục khi nó đã trống:
/// người dùng có thể đã giải nén thẳng ra Desktop hay để chung với file khác.
/// </summary>
public static class DonMay
{
    /// <summary>Danh sách file của gói, do scripts/DongGoi.ps1 ghi lúc đóng gói.</summary>
    public const string TenDanhSach = "go-cai-dat.txt";
    /// <summary>Những thứ phần mềm tạo trong <see cref="ThuMucMayNay.Goc"/>.</summary>
    private static readonly string[] MucRieng = ["ketnoi.json", "Images", "logs", "SaoLuuTuDong"];

    public static bool NamTrong(string duongDan, string thuMuc)
    {
        static string CoDuoi(string p) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(p)) + Path.DirectorySeparatorChar;
        return CoDuoi(duongDan).StartsWith(CoDuoi(thuMuc), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Đường dẫn đầy đủ các file của gói. Rỗng nếu không có danh sách, tức là đang chạy từ mã nguồn.</summary>
    public static IReadOnlyList<string> FileCuaPhanMem(string thuMuc)
    {
        var danhSach = Path.Combine(thuMuc, TenDanhSach);
        if (!File.Exists(danhSach)) return [];
        return File.ReadAllLines(danhSach)
            .Append(TenDanhSach).Append("appsettings.Local.json")   // file sau do cửa hàng tự tạo từ file mẫu kèm theo
            .Select(d => d.Trim()).Where(d => d.Length > 0 && !Path.IsPathRooted(d))
            .Select(d => Path.GetFullPath(Path.Combine(thuMuc, d))).Where(f => NamTrong(f, thuMuc))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Xóa các file rồi các thư mục con đã trống. Trả về file chưa xóa được vì đang được dùng, ví dụ chính phần mềm đang chạy.</summary>
    public static IReadOnlyList<string> XoaFile(string thuMuc, IReadOnlyList<string> files)
    {
        var chuaXoa = files.Where(f => !Thu(() => File.Delete(f))).ToList();
        var goc = Path.TrimEndingDirectorySeparator(Path.GetFullPath(thuMuc));
        var thuMucCon = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in files)
            for (var d = Path.GetDirectoryName(f); d is not null && d.Length > goc.Length; d = Path.GetDirectoryName(d)) thuMucCon.Add(d);
        foreach (var d in thuMucCon.OrderByDescending(d => d.Length)) XoaNeuTrong(d);
        return chuaXoa;
    }

    /// <summary>Xóa kết nối đã lưu, ảnh, nhật ký và bản tự sao lưu. Trả về những thứ chưa xóa được.</summary>
    public static IReadOnlyList<string> XoaThuMucRieng(string goc)
    {
        var chuaXoa = new List<string>();
        foreach (var muc in MucRieng.Select(m => Path.Combine(goc, m)))
        {
            var xong = Directory.Exists(muc) ? Thu(() => Directory.Delete(muc, recursive: true)) : Thu(() => File.Delete(muc));
            if (!xong) chuaXoa.Add(muc);
        }
        XoaNeuTrong(goc);
        return chuaXoa;
    }

    /// <summary>
    /// Lệnh chạy ngầm để dọn nốt: file exe không tự xóa được khi đang chạy, nên thử lại mỗi giây tới khi phần mềm đóng,
    /// rồi xóa thư mục phần mềm nếu đã trống và thư mục tạm .NET dùng để bung exe.
    /// </summary>
    /// <param name="files">File đầu tiên là file bị giữ lâu nhất (exe).</param>
    public static ProcessStartInfo LenhDonNot(IReadOnlyList<string> files, string thuMuc, string thuMucBungExe)
    {
        // Đường dẫn truyền qua biến môi trường nên dấu tiếng Việt, dấu cách hay ký tự & đều không làm hỏng lệnh
        var lenh = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
        {
            CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Environment.SystemDirectory,
        };
        for (var i = 0; i < files.Count; i++) lenh.Environment[$"PCA_FILE{i}"] = files[i];
        lenh.Environment["PCA_THUMUC"] = Path.TrimEndingDirectorySeparator(thuMuc);
        lenh.Environment["PCA_BUNG"] = thuMucBungExe;
        var ten = string.Join(" ", Enumerable.Range(0, files.Count).Select(i => $"\"%PCA_FILE{i}%\""));
        lenh.Arguments = $"/d /s /v:off /c \"for /l %i in (1,1,90) do @(del /f /q {ten} 2>nul & if exist \"%PCA_FILE0%\" (ping -n 2 127.0.0.1 >nul) "
            + "else (rd \"%PCA_THUMUC%\" 2>nul & rd /s /q \"%PCA_BUNG%\" 2>nul & exit))\"";
        return lenh;
    }

    private static void XoaNeuTrong(string thuMuc)
    {
        if (Directory.Exists(thuMuc) && !Directory.EnumerateFileSystemEntries(thuMuc).Any()) Thu(() => Directory.Delete(thuMuc));
    }

    private static bool Thu(Action xoa)
    {
        try
        {
            xoa();
            return true;
        }
        catch (DirectoryNotFoundException)
        {
            return true;   // vốn không có
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
