using System.Windows;
using PCManagement.Application.Common.Abstractions;

namespace PCManagement.WPF.Services;

public class DialogService : IDialogService
{
    public void ThongBao(string noiDung, string tieuDe = "Thông báo")
        => MessageBox.Show(noiDung, tieuDe, MessageBoxButton.OK, MessageBoxImage.Information);

    public void BaoLoi(string noiDung, string tieuDe = "Lỗi")
        => MessageBox.Show(noiDung, tieuDe, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool XacNhan(string noiDung, string tieuDe = "Xác nhận")
        => MessageBox.Show(noiDung, tieuDe, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
