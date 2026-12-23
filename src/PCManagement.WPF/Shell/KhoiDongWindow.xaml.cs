using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace PCManagement.WPF.Shell;

/// <summary>Cửa sổ chờ lúc mở phần mềm: cho biết đang bật SQL Server hay đang tạo CSDL, và đã chờ bao lâu.</summary>
public partial class KhoiDongWindow : Window, IProgress<string>
{
    private readonly CancellationTokenSource _huy = new();
    private readonly Stopwatch _daCho = Stopwatch.StartNew();
    private readonly DispatcherTimer _dongHo = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool _duocDong;

    public KhoiDongWindow()
    {
        InitializeComponent();
        _dongHo.Tick += (_, _) => txtDaCho.Text = $"Đã chờ {_daCho.Elapsed:m\\:ss}";
        _dongHo.Start();
    }

    /// <summary>Bị hủy khi người dùng bấm Thoát trong lúc chờ SQL Server.</summary>
    public CancellationToken Huy => _huy.Token;

    public void Report(string value) => Dispatcher.BeginInvoke(() => txtTrangThai.Text = value);

    /// <summary>Từ bước này không cho thoát giữa chừng, vì CSDL đang được tạo hoặc nâng cấp.</summary>
    public void KhongChoThoat(string trangThai)
    {
        Report(trangThai);
        nutThoat.Visibility = Visibility.Hidden;
    }

    public void Dong()
    {
        _duocDong = true;
        _dongHo.Stop();
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (_duocDong) return;
        e.Cancel = true;   // Alt+F4: xử lý như nút Thoát, App đóng cửa sổ sau khi việc đang chạy đã dừng
        if (nutThoat.IsVisible) _huy.Cancel();
    }

    private void Thoat_Click(object sender, RoutedEventArgs e) => _huy.Cancel();
}
