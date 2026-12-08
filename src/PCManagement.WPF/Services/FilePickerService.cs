using Microsoft.Win32;
using PCManagement.Application.Common.Abstractions;

namespace PCManagement.WPF.Services;

public class FilePickerService : IFilePickerService
{
    public string? ChonFileMo(string boLoc, string tieuDe = "Chọn file")
    {
        var dlg = new OpenFileDialog { Filter = boLoc, Title = tieuDe };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public string? ChonFileLuu(string boLoc, string tenMacDinh, string tieuDe = "Lưu file")
    {
        var dlg = new SaveFileDialog { Filter = boLoc, FileName = tenMacDinh, Title = tieuDe };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public string? ChonThuMuc(string tieuDe = "Chọn thư mục")
    {
        var dlg = new OpenFolderDialog { Title = tieuDe };
        return dlg.ShowDialog() == true ? dlg.FolderName : null;
    }
}
