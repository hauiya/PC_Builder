namespace PCManagement.Tests.TestData;

/// <summary>Đường dẫn tới file báo giá NPP mẫu trong docs/sample-data (tìm ngược từ thư mục bin).</summary>
public static class FileMau
{
    private static readonly Lazy<string> ThuMuc = new(() =>
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "docs", "sample-data")))
            dir = dir.Parent;
        return dir is null
            ? throw new DirectoryNotFoundException("Không tìm thấy docs/sample-data")
            : Path.Combine(dir.FullName, "docs", "sample-data");
    });

    public static string NppA => Path.Combine(ThuMuc.Value, "BaoGia_NPP_A_12-2026.xlsx");
    public static string NppB => Path.Combine(ThuMuc.Value, "BaoGia_NPP_B_VGA.csv");
}
