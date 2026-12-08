namespace PCManagement.Application.Common.Abstractions;

/// <summary>Chọn file/thư mục. Cài đặt ở WPF.</summary>
public interface IFilePickerService
{
    /// <param name="boLoc">Ví dụ: "Excel|*.xlsx;*.xls|CSV|*.csv"</param>
    string? ChonFileMo(string boLoc, string tieuDe = "Chọn file");
    string? ChonFileLuu(string boLoc, string tenMacDinh, string tieuDe = "Lưu file");
    string? ChonThuMuc(string tieuDe = "Chọn thư mục");
}
