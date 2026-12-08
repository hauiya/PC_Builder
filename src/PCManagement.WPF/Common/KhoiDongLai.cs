using System.Diagnostics;

namespace PCManagement.WPF.Common;

/// <summary>Mở lại chính ứng dụng rồi thoát phiên hiện tại (dùng sau khi khôi phục dữ liệu).</summary>
public static class KhoiDongLai
{
    public static void ThucHien()
    {
        if (Environment.ProcessPath is { } exe) Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
        System.Windows.Application.Current.Shutdown();
    }
}
