using System.Windows;
using System.Windows.Controls;
using PCManagement.WPF.Features.Settings.ViewModels;

namespace PCManagement.WPF.Features.Settings.Views;

/// <summary>Code-behind chỉ lấy mật khẩu từ PasswordBox (WPF không cho binding) và xóa ô sau khi xong.</summary>
public partial class TaiKhoanView : UserControl
{
    public TaiKhoanView()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is TaiKhoanViewModel cu) cu.CanXoaMatKhau -= XoaMatKhau;
            if (e.NewValue is TaiKhoanViewModel moi) moi.CanXoaMatKhau += XoaMatKhau;
        };
    }

    private TaiKhoanViewModel? Vm => DataContext as TaiKhoanViewModel;

    private void DoiMatKhau_Click(object sender, RoutedEventArgs e)
        => Vm?.DoiMatKhauCommand.Execute(new DoiMatKhauThamSo(oCu.Password, oMoi.Password, oNhapLai.Password));

    private void ThemNguoiDung_Click(object sender, RoutedEventArgs e)
        => Vm?.ThemNguoiDungCommand.Execute(new ThemNguoiDungThamSo(oMatKhauMoi.Password));

    private void XoaMatKhau()
    {
        oCu.Clear();
        oMoi.Clear();
        oNhapLai.Clear();
        oMatKhauMoi.Clear();
    }
}
