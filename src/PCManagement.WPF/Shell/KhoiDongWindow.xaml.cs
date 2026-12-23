using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Threading;
using PCManagement.WPF.Common;

namespace PCManagement.WPF.Shell;

/// <summary>
/// Cửa sổ chờ lúc mở phần mềm: cho biết đang bật SQL Server hay đang tạo CSDL và đã chờ bao lâu,
/// hỏi có cài LocalDB không khi máy chưa có SQL Server.
/// </summary>
public partial class KhoiDongWindow : Window, IProgress<string>
{
    private readonly CancellationTokenSource _huy = new();
    private readonly Stopwatch _daCho = Stopwatch.StartNew();
    private readonly DispatcherTimer _dongHo = new() { Interval = TimeSpan.FromSeconds(1) };
    private TaskCompletionSource<bool>? _traLoi;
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

    /// <summary>Hiện câu hỏi cài LocalDB và chờ trả lời. Gọi được từ luồng nền.</summary>
    public Task<bool> HoiCaiLocalDbAsync(string lyDo) => Dispatcher.InvokeAsync(() =>
    {
        _traLoi = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        txtLyDo.Text = lyDo;
        HienCauHoi(true);
        Activate();
        return _traLoi.Task;
    }).Task.Unwrap();

    private void TraLoi(bool dongY)
    {
        HienCauHoi(false);
        _daCho.Restart();
        _traLoi?.TrySetResult(dongY);
    }

    private void HienCauHoi(bool hien)
    {
        khungHoi.Visibility = hien ? Visibility.Visible : Visibility.Collapsed;
        khungCho.Visibility = hien ? Visibility.Collapsed : Visibility.Visible;
    }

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
        e.Cancel = true;   // Alt+F4: xử lý như nút Thoát / Không cài, App đóng cửa sổ sau khi việc đang chạy đã dừng
        if (khungHoi.IsVisible) TraLoi(false);
        else if (nutThoat.IsVisible) _huy.Cancel();
    }

    private void Thoat_Click(object sender, RoutedEventArgs e) => _huy.Cancel();
    private void Cai_Click(object sender, RoutedEventArgs e) => TraLoi(true);
    private void KhongCai_Click(object sender, RoutedEventArgs e) => TraLoi(false);

    /// <summary>Tag của link là địa chỉ web, hoặc tên file trong thư mục CaiDat.</summary>
    private void DieuKhoan_Click(object sender, RoutedEventArgs e)
    {
        var dich = (string)((Hyperlink)sender).Tag;
        MoFile.Mo(dich.StartsWith("https://", StringComparison.Ordinal) ? dich : Path.Combine(AppContext.BaseDirectory, "CaiDat", dich));
    }
}
