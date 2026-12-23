using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using PCManagement.WPF.Common;

namespace PCManagement.WPF.Controls;

/// <summary>
/// Ô mật khẩu có nút hiện / ẩn và nút sao chép.
/// PasswordBox của WPF cho dán nhưng chặn sao chép, nên lệnh Copy / Cut (Ctrl+C, Ctrl+X, chuột phải) được xử lý ở đây.
/// </summary>
public partial class OMatKhau : UserControl
{
    private const string BieuTuongChep = "\uE8C8", BieuTuongXong = "\uE73E", BieuTuongHien = "\uE7B3", BieuTuongAn = "\uED1A";

    public OMatKhau()
    {
        InitializeComponent();
        oAn.CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy, (_, _) => Chep(), CoMatKhau));
        oAn.CommandBindings.Add(new CommandBinding(ApplicationCommands.Cut, (_, _) => { if (Chep()) oAn.Clear(); }, CoMatKhau));
        Loaded += (_, _) =>
        {
            // Trình đọc màn hình đọc tên đặt ở ngoài cho ô bên trong
            var ten = AutomationProperties.GetName(this);
            AutomationProperties.SetName(oAn, ten);
            AutomationProperties.SetName(oHien, ten);
            AutomationProperties.SetName(nutHien, $"Hiện hoặc ẩn: {ten}");
            AutomationProperties.SetName(nutChep, $"Sao chép: {ten}");
        };
    }

    private bool DangHien => oHien.Visibility == Visibility.Visible;

    public string MatKhau => DangHien ? oHien.Text : oAn.Password;

    public void Clear()
    {
        oAn.Clear();
        oHien.Clear();
    }

    private void CoMatKhau(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = MatKhau.Length > 0;

    private void Hien_Click(object sender, RoutedEventArgs e)
    {
        var (tu, sang) = DangHien ? ((Control)oHien, (Control)oAn) : (oAn, oHien);
        if (DangHien) oAn.Password = oHien.Text; else oHien.Text = oAn.Password;
        sang.Visibility = Visibility.Visible;
        tu.Visibility = Visibility.Collapsed;
        nutHien.Content = DangHien ? BieuTuongAn : BieuTuongHien;
        nutHien.ToolTip = DangHien ? "Ẩn mật khẩu" : "Hiện mật khẩu";
        sang.Focus();
    }

    private void Chep_Click(object sender, RoutedEventArgs e) => Chep();

    private bool Chep()
    {
        if (!BoNhoTam.Chep(MatKhau)) return false;
        _ = BaoDaChepAsync();
        return true;
    }

    /// <summary>Đổi biểu tượng thành dấu tích trong chốc lát để biết đã chép.</summary>
    private async Task BaoDaChepAsync()
    {
        nutChep.Content = BieuTuongXong;
        await Task.Delay(1500);
        nutChep.Content = BieuTuongChep;
    }
}
