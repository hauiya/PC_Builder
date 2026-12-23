using System.Runtime.InteropServices;
using System.Text;

namespace PCManagement.WPF.Services;

/// <summary>Đóng các hộp thoại của Windows (xác nhận, chọn file…) mà phần mềm đang mở. Câu hỏi Có / Không coi như trả lời Không.</summary>
internal static class HopThoaiWindows
{
    private const uint WM_CLOSE = 0x0010;
    private const uint WM_COMMAND = 0x0111;
    private const int IDNO = 7;

    public static void DongTatCa() => EnumThreadWindows(GetCurrentThreadId(), (cuaSo, _) =>
    {
        var lop = new StringBuilder(16);
        if (IsWindowVisible(cuaSo) && GetClassName(cuaSo, lop, lop.Capacity) > 0 && lop.ToString() == "#32770")
        {
            PostMessage(cuaSo, WM_COMMAND, IDNO, 0);   // hộp Có / Không không nhận lệnh đóng cửa sổ
            PostMessage(cuaSo, WM_CLOSE, 0, 0);
        }
        return true;
    }, 0);

    private delegate bool XetCuaSo(nint cuaSo, nint thamSo);

    [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint luong, XetCuaSo xet, nint thamSo);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint cuaSo, StringBuilder ten, int dai);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint cuaSo);
    [DllImport("user32.dll")] private static extern bool PostMessage(nint cuaSo, uint thongDiep, nint w, nint l);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
}
