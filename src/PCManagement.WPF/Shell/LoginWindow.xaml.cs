using System.Windows;

namespace PCManagement.WPF.Shell;

/// <summary>
/// Code-behind chỉ làm phần giao diện: lấy mật khẩu từ PasswordBox (WPF không cho binding mật khẩu),
/// bật/tắt "Hiện mật khẩu" và đóng cửa sổ. Kiểm tra đăng nhập nằm trong LoginViewModel.
/// Mở dạng hộp thoại (ShowDialog): đúng → DialogResult = true; Thoát/đóng → false.
/// </summary>
public partial class LoginWindow : Window
{
    private readonly LoginViewModel _vm;

    public LoginWindow(LoginViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        _vm.DangNhapThanhCong += () => DialogResult = true;
        _vm.DangNhapThatBai += () =>
        {
            oMatKhau.Clear();
            oMatKhauHien.Clear();
            if (chkHienMatKhau.IsChecked == true) oMatKhauHien.Focus(); else oMatKhau.Focus();
        };
        Loaded += (_, _) => oTen.Focus();
    }

    /// <summary>Hiện ở đầu cửa sổ, ví dụ "Tài khoản vừa bị khóa".</summary>
    public string? ThongBao { set => _vm.LyDoDangXuat = value; }

    private string MatKhauDangNhap => chkHienMatKhau.IsChecked == true ? oMatKhauHien.Text : oMatKhau.Password;

    private void HienMatKhau_Changed(object sender, RoutedEventArgs e)
    {
        if (chkHienMatKhau.IsChecked == true)
        {
            oMatKhauHien.Text = oMatKhau.Password;
            oMatKhauHien.Visibility = Visibility.Visible;
            oMatKhau.Visibility = Visibility.Collapsed;
        }
        else
        {
            oMatKhau.Password = oMatKhauHien.Text;
            oMatKhau.Visibility = Visibility.Visible;
            oMatKhauHien.Visibility = Visibility.Collapsed;
        }
    }

    private void DangNhap_Click(object sender, RoutedEventArgs e) => _vm.DangNhapCommand.Execute(MatKhauDangNhap);

    private void Thoat_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
