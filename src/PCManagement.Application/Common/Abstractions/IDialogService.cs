namespace PCManagement.Application.Common.Abstractions;

/// <summary>Hộp thoại. Cài đặt ở WPF; ViewModel chỉ biết interface này (không gọi MessageBox trực tiếp).</summary>
public interface IDialogService
{
    void ThongBao(string noiDung, string tieuDe = "Thông báo");
    void BaoLoi(string noiDung, string tieuDe = "Lỗi");
    bool XacNhan(string noiDung, string tieuDe = "Xác nhận");
}
