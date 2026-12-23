using System.Runtime.InteropServices;
using System.Windows;

namespace PCManagement.WPF.Common;

public static class BoNhoTam
{
    /// <summary>Chép chữ vào bộ nhớ tạm của Windows. false nếu không có gì để chép hoặc chương trình khác đang giữ bộ nhớ tạm.</summary>
    public static bool Chep(string? chu)
    {
        if (string.IsNullOrEmpty(chu)) return false;
        try
        {
            Clipboard.SetText(chu);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }
}
