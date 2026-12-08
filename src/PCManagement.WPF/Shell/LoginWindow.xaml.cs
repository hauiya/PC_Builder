using System.Windows;

namespace PCManagement.WPF.Shell;

/// <summary>
/// Code-behind chỉ làm phần giao diện: lấy mật khẩu từ PasswordBox (WPF không cho binding mật khẩu)
/// và đóng cửa sổ khi đăng nhập thành công.
/// </summary>
public partial class LoginWindow : Window
{
    private readonly LoginViewModel _vm;

    public LoginWindow(LoginViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        _vm.DangNhapThanhCong += () => DialogResult = true;
        _vm.DangNhapThatBai += () => { oMatKhau.Clear(); oMatKhau.Focus(); };
        Loaded += (_, _) => oTen.Focus();
    }

    private void DangNhap_Click(object sender, RoutedEventArgs e) => _vm.DangNhapCommand.Execute(oMatKhau.Password);
}
