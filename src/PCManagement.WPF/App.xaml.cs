using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PCManagement.Application;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Infrastructure;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.WPF.Services;
using PCManagement.WPF.Shell;

namespace PCManagement.WPF;

/// <summary>
/// Composition Root: nơi duy nhất nối các tầng lại với nhau.
/// Lưu ý: trong namespace PCManagement.*, chữ "Application" trỏ tới project PCManagement.Application,
/// nên lớp WPF phải viết đầy đủ System.Windows.Application.
/// </summary>
public partial class App : System.Windows.Application
{
    private readonly IHost _host;

    public static IServiceProvider Services => ((App)Current)._host.Services;

    public App()
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        // Định dạng số, ngày trong binding theo tiếng Việt (dd/MM/yyyy, dấu chấm hàng nghìn)
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage("vi-VN")));

        // Lựa chọn ở màn "Kết nối dữ liệu" của máy này, ghi đè chuỗi kết nối trong appsettings
        var khoKetNoi = new KhoCauHinhKetNoi(KhoCauHinhKetNoi.DuongDanMacDinh, new BaoVeDpapi());

        _host = Host.CreateDefaultBuilder()
            .UseContentRoot(AppContext.BaseDirectory)
            .ConfigureAppConfiguration(cfg =>
            {
                cfg.Sources.Clear();
                cfg.SetBasePath(AppContext.BaseDirectory)
                   .AddJsonFile("appsettings.json", optional: false)
                   .AddJsonFile("appsettings.Local.json", optional: true)
                   .AddInMemoryCollection(khoKetNoi.TaoGhiDe());
            })
            .ConfigureServices((ctx, services) =>
            {
                services.AddApplication();
                services.AddInfrastructure(ctx.Configuration);
                services.AddWpf();
                services.AddSingleton(khoKetNoi);
                services.AddSingleton<ISqlTrenMay, SqlTrenMay>();
                services.AddSingleton<TuDongKetNoi>();
                services.AddSingleton<MoDuLieu>();
            })
            .Build();

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += (_, e) => { GhiLog(e.Exception); e.SetObserved(); };
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var cho = new KhoiDongWindow();
        cho.Show();
        await _host.StartAsync();

        try
        {
            if (!await MoDuLieuAsync(cho)) return;
        }
        catch (OperationCanceledException) when (cho.Huy.IsCancellationRequested)
        {
            Shutdown();
            return;
        }
        catch (Exception ex)
        {
            cho.Dong();
            GhiLog(ex);
            // Chưa có CSDL thì không đăng nhập được → cho chọn lại kết nối ngay, đóng lại thì thoát.
            var loi = ex is BusinessException ? ex.Message
                : LoiKetNoi.DienGiai(ex) ?? $"Không khởi tạo được cơ sở dữ liệu: {ex.GetBaseException().Message}";
            if (!_host.Services.GetRequiredService<KetNoiDuLieu>().MoManHinh(loi)) Shutdown();
            return;
        }

        // Cách khởi động (giống bản giao diện trước):
        // 1. Tạo và mở màn hình chính trước, rồi ẩn đi.
        // 2. Hiện cửa sổ Đăng nhập dạng hộp thoại.
        // 3. Đăng nhập đúng → hiện lại màn hình chính; bấm Thoát/đóng → tắt ứng dụng.
        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Closed += (_, _) => Shutdown();
        MainWindow = mainWindow;
        mainWindow.Show();
        mainWindow.Hide();
        // Đóng cửa sổ chờ sau khi Đăng nhập đã hiện, nếu không Windows chuyển sang ứng dụng khác và Đăng nhập bị che
        _ = Dispatcher.BeginInvoke(cho.Dong, DispatcherPriority.ApplicationIdle);
        await _host.Services.GetRequiredService<PhienLamViec>().YeuCauDangNhapAsync();
    }

    /// <returns>false nếu phần mềm đang tắt hoặc đang khởi động lại.</returns>
    private async Task<bool> MoDuLieuAsync(KhoiDongWindow cho)
    {
        var moDuLieu = _host.Services.GetRequiredService<MoDuLieu>();
        while (true)
        {
            // Task.Run: SqlClient và EF có đoạn chạy đồng bộ, không để treo cửa sổ chờ
            var kq = await Task.Run(() => moDuLieu.ChayAsync(cho));
            if (kq == KetQuaMoDuLieu.SanSang) return true;
            if (kq == KetQuaMoDuLieu.Thoat)
            {
                Shutdown();
                return false;
            }
            // Máy nhân viên: nhập địa chỉ máy chủ, xong thì phần mềm khởi động lại. Đóng màn đó thì quay về câu hỏi vai trò.
            cho.Hide();
            if (_host.Services.GetRequiredService<KetNoiDuLieu>().MoManHinh(laMayNhanVien: true)) return false;
            cho.Show();
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await _host.StopAsync(TimeSpan.FromSeconds(3));
        _host.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        GhiLog(e.Exception);
        MessageBox.Show($"Đã xảy ra lỗi không mong muốn:\n{e.Exception.GetBaseException().Message}",
            "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    internal static void GhiLog(Exception ex)
    {
        try
        {
            var thuMuc = Path.Combine(ThuMucMayNay.Goc, "logs");
            Directory.CreateDirectory(thuMuc);
            File.AppendAllText(Path.Combine(thuMuc, $"loi-{DateTime.Now:yyyyMMdd}.txt"),
                $"[{DateTime.Now:HH:mm:ss}] {ex}\n\n");
        }
        catch
        {
            // Ghi log thất bại thì bỏ qua, không được làm sập ứng dụng.
        }
    }
}
