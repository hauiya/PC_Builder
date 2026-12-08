using System.Diagnostics;
using PCManagement.Application.Common.Exceptions;

namespace PCManagement.WPF.Common;

/// <summary>Mở file bằng chương trình mặc định của Windows (trình đọc PDF, Excel…).</summary>
public static class MoFile
{
    public static void Mo(string duongDan)
    {
        try
        {
            Process.Start(new ProcessStartInfo(duongDan) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            throw new BusinessException($"Không mở được file (máy chưa có chương trình đọc file này?):\n{duongDan}", ex);
        }
    }
}
