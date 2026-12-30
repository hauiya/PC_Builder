using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Threading;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.WPF.Common;

namespace PCManagement.WPF.Shell;

/// <summary>
/// Cửa sổ chờ lúc mở phần mềm: lần đầu thì hỏi máy này là máy chủ hay máy nhân viên, sau đó cho biết đang bật SQL Server
/// hay đang tạo CSDL và đã chờ bao lâu, hỏi có cài LocalDB không khi máy chủ chưa có SQL Server. <see cref="MoDuLieu"/> gọi từ luồng nền.
/// </summary>
public partial class KhoiDongWindow : Window, ICuaSoCho
{
    private readonly CancellationTokenSource _huy = new();
    private readonly Stopwatch _daCho = Stopwatch.StartNew();
    private readonly DispatcherTimer _dongHo = new() { Interval = TimeSpan.FromSeconds(1) };
    private TaskCompletionSource<bool>? _traLoi;
    private TaskCompletionSource<bool?>? _vaiTro;
    private bool _duocDong;

    public KhoiDongWindow()
    {
        InitializeComponent();
        _dongHo.Tick += (_, _) => txtDaCho.Text = $"Đã chờ {_daCho.Elapsed:m\\:ss}";
        _dongHo.Start();
    }

    public CancellationToken Huy => _huy.Token;

    public void Report(string value) => Dispatcher.BeginInvoke(() => txtTrangThai.Text = value);

    public Task<bool?> HoiLaMayChuAsync() => Dispatcher.InvokeAsync(() =>
    {
        _vaiTro = new TaskCompletionSource<bool?>(TaskCreationOptions.RunContinuationsAsynchronously);
        Hien(khungVaiTro);
        Activate();
        return _vaiTro.Task;
    }).Task.Unwrap();

    public Task<bool> HoiCaiLocalDbAsync(string lyDo) => Dispatcher.InvokeAsync(() =>
    {
        _traLoi = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        txtLyDo.Text = lyDo;
        Hien(khungHoi);
        Activate();
        return _traLoi.Task;
    }).Task.Unwrap();

    private void ChonVaiTro(bool? laMayChu)
    {
        Hien(khungCho);
        _daCho.Restart();
        _vaiTro?.TrySetResult(laMayChu);
    }

    private void TraLoi(bool dongY)
    {
        Hien(khungCho);
        _daCho.Restart();
        _traLoi?.TrySetResult(dongY);
    }

    private void Hien(UIElement khung)
    {
        foreach (var k in new UIElement[] { khungCho, khungVaiTro, khungHoi })
            k.Visibility = k == khung ? Visibility.Visible : Visibility.Collapsed;
    }

    public void KhongChoThoat(string trangThai) => Dispatcher.Invoke(() =>
    {
        txtTrangThai.Text = trangThai;
        nutThoat.Visibility = Visibility.Hidden;
    });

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
        if (khungVaiTro.IsVisible) ChonVaiTro(null);
        else if (khungHoi.IsVisible) TraLoi(false);
        else if (nutThoat.IsVisible) _huy.Cancel();
    }

    private void Thoat_Click(object sender, RoutedEventArgs e) => _huy.Cancel();
    private void MayChu_Click(object sender, RoutedEventArgs e) => ChonVaiTro(true);
    private void MayNhanVien_Click(object sender, RoutedEventArgs e) => ChonVaiTro(false);
    private void ThoatVaiTro_Click(object sender, RoutedEventArgs e) => ChonVaiTro(null);
    private void Cai_Click(object sender, RoutedEventArgs e) => TraLoi(true);
    private void KhongCai_Click(object sender, RoutedEventArgs e) => TraLoi(false);

    /// <summary>Tag của link là địa chỉ web, hoặc tên file trong thư mục CaiDat.</summary>
    private void DieuKhoan_Click(object sender, RoutedEventArgs e)
    {
        var dich = (string)((Hyperlink)sender).Tag;
        MoFile.Mo(dich.StartsWith("https://", StringComparison.Ordinal) ? dich : Path.Combine(AppContext.BaseDirectory, "CaiDat", dich));
    }
}
