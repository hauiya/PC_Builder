using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace PCManagement.WPF.Services;

/// <summary>Dấu vết nằm ngoài thư mục phần mềm: lối tắt người dùng tự tạo, và luật tường lửa theo HuongDanKetNoiWifi.md.</summary>
internal static class DauVetWindows
{
    private const string TenLuat = "PCManagement SQL 1433";
    private static readonly string Netsh = Path.Combine(Environment.SystemDirectory, "netsh.exe");

    /// <summary>Xóa lối tắt trỏ tới đúng file exe này trên Desktop, menu Start và thanh tác vụ.</summary>
    public static void XoaLoiTat(string exe)
    {
        string[] noiTim =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"),
        ];
        try
        {
            if (Type.GetTypeFromProgID("WScript.Shell") is not { } loai) return;
            dynamic shell = Activator.CreateInstance(loai)!;
            foreach (var lnk in noiTim.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*.lnk")))
                if (string.Equals((string)shell.CreateShortcut(lnk).TargetPath, exe, StringComparison.OrdinalIgnoreCase)) File.Delete(lnk);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException)
        {
            // Lối tắt còn sót không chạy được gì nữa, người dùng tự xóa cũng được.
        }
    }

    public static bool CoLuatTuongLua()
    {
        using var p = Process.Start(new ProcessStartInfo(Netsh, $"advfirewall firewall show rule name=\"{TenLuat}\"") { CreateNoWindow = true, RedirectStandardOutput = true })!;
        p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return p.ExitCode == 0;
    }

    /// <summary>Windows hỏi quyền quản trị. false nếu người dùng không đồng ý.</summary>
    public static async Task<bool> XoaLuatTuongLuaAsync()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(Netsh, $"advfirewall firewall delete rule name=\"{TenLuat}\"")
            {
                UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden,
            })!;
            await p.WaitForExitAsync();
            return p.ExitCode == 0;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
