using System.Windows;

namespace PCManagement.WPF.Shell;

/// <summary>Code-behind chỉ lấy mật khẩu từ PasswordBox và đóng cửa sổ; phần kiểm tra nằm trong KetNoiViewModel.</summary>
public partial class KetNoiWindow : Window
{
    private readonly KetNoiViewModel _vm;

    public KetNoiWindow(KetNoiViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        oMatKhau.Password = vm.MatKhauDaLuu;
        _vm.DaLuu += () => DialogResult = true;
    }

    private void Thu_Click(object sender, RoutedEventArgs e) => _vm.ThuKetNoiCommand.Execute(oMatKhau.Password);
    private void Luu_Click(object sender, RoutedEventArgs e) => _vm.LuuCommand.Execute(oMatKhau.Password);
}
