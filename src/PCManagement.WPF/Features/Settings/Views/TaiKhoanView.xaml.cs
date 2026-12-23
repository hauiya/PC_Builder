using System.Windows;
using System.Windows.Controls;
using PCManagement.WPF.Common;
using PCManagement.WPF.Features.Settings.ViewModels;

namespace PCManagement.WPF.Features.Settings.Views;

/// <summary>Code-behind chỉ lấy mật khẩu từ ô mật khẩu (WPF không cho binding), xóa ô sau khi xong và sao chép.</summary>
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
        => Vm?.DoiMatKhauCommand.Execute(new DoiMatKhauThamSo(oCu.MatKhau, oMoi.MatKhau, oNhapLai.MatKhau));

    private void TaoChu_Click(object sender, RoutedEventArgs e) => Vm?.TaoChuCuaHangCommand.Execute(oMatKhauChu.MatKhau);

    private void LuuTaiKhoan_Click(object sender, RoutedEventArgs e) => Vm?.LuuTaiKhoanCommand.Execute(oMatKhauMoi.MatKhau);

    private void ChepMatKhauVuaCap_Click(object sender, RoutedEventArgs e)
    {
        if (BoNhoTam.Chep(oVuaCap.Text)) nutChepVuaCap.Content = "Đã chép";
    }

    private void XoaMatKhau()
    {
        oCu.Clear();
        oMoi.Clear();
        oNhapLai.Clear();
        oMatKhauMoi.Clear();
        oMatKhauChu.Clear();
    }
}
