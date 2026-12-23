using PCManagement.Application.Common.Abstractions;

namespace PCManagement.WPF.Common;

/// <summary>Các bước chung khi xuất báo cáo: chọn nơi lưu, ghi file, hỏi mở file.</summary>
public static class XuatBaoCao
{
    /// <param name="duoi">".pdf" hoặc ".xlsx".</param>
    public static async Task LuuAsync(IFilePickerService filePicker, IDialogService dialog, string tenGoiY, string duoi, Func<string, Task> xuat)
    {
        var boLoc = duoi == ".pdf" ? "PDF|*.pdf" : "Excel|*.xlsx";
        var file = filePicker.ChonFileLuu(boLoc, tenGoiY + duoi, "Lưu báo cáo");
        if (file is null) return;
        await xuat(file);
        if (dialog.XacNhan($"Đã lưu file:\n{file}\n\nMở file ngay?", "Xuất báo cáo")) MoFile.Mo(file);
    }
}
