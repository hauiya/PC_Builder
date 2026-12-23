using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PCManagement.Application;
using PCManagement.Infrastructure;
using PCManagement.Infrastructure.Persistence;
using PCManagement.WPF.Services;
using PCManagement.WPF.Shell;

namespace PCAdvisor.Demo;

/// <summary>
/// Composition root của bản chạy thử: giống App của PCManagement.WPF, khác ở chỗ
/// dữ liệu lưu trong file XML (thư mục DuLieu cạnh exe) thay cho SQL Server.
/// </summary>
public partial class App : System.Windows.Application
{
    private readonly IHost _host;
    private readonly string _thuMucDuLieu = ThuMucDuLieu();

    public App()
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage("vi-VN")));

        _host = Host.CreateDefaultBuilder()
            .UseContentRoot(AppContext.BaseDirectory)
            .ConfigureAppConfiguration(cfg =>
            {
                cfg.Sources.Clear();
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["App:ImageFolder"] = Path.Combine(_thuMucDuLieu, "Images"),
                    ["App:AnhTrongCSDL"] = "false",   // bản một máy: ảnh chỉ cần nằm trong thư mục, không ghi vào XML
                });
            })
            .ConfigureServices((ctx, services) =>
            {
                services.AddApplication();
                services.AddInfrastructure(ctx.Configuration);
                services.AddWpf();
                services.DungLuuTruXml(_thuMucDuLieu);   // thay SQL Server bằng file XML
            })
            .Build();

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += (_, e) => { GhiLog(e.Exception); e.SetObserved(); };
    }

    /// <summary>Thư mục DuLieu cạnh exe (mang cả thư mục đi máy khác được); nếu không ghi được thì dùng %LocalAppData%.</summary>
    private static string ThuMucDuLieu()
    {
        var canhExe = Path.Combine(AppContext.BaseDirectory, "DuLieu");
        try
        {
            Directory.CreateDirectory(canhExe);
            var thu = Path.Combine(canhExe, ".kiemtra");
            File.WriteAllText(thu, "");
            File.Delete(thu);
            return canhExe;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PCAdvisor_Demo", "DuLieu");
        }
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        await _host.StartAsync();

        try
        {
            await _host.Services.GetRequiredService<IDatabaseInitializer>().KhoiTaoAsync();
        }
        catch (Exception ex)
        {
            GhiLog(ex);
            MessageBox.Show(
                "Không đọc được file dữ liệu:\n" + Path.Combine(_thuMucDuLieu, KhoFileXml.TenFile) + "\n\n" +
                "Có thể file đã bị sửa tay hoặc hỏng. Đổi tên/xóa file đó (hoặc khôi phục từ file .bak cùng thư mục) rồi mở lại.\n\n" +
                $"Chi tiết: {ex.GetBaseException().Message}",
                "Lỗi dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown();
            return;
        }

        if (!_host.Services.GetRequiredService<PhienLamViec>().HienDangNhap())
        {
            Shutdown();
            return;
        }

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Title += " – bản chạy thử";
        mainWindow.Closed += (_, _) => Shutdown();
        MainWindow = mainWindow;
        await _host.Services.GetRequiredService<MainViewModel>().KhoiDongAsync();
        mainWindow.Show();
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

    private void GhiLog(Exception ex)
    {
        try
        {
            var thuMuc = Path.Combine(_thuMucDuLieu, "logs");
            Directory.CreateDirectory(thuMuc);
            File.AppendAllText(Path.Combine(thuMuc, $"loi-{DateTime.Now:yyyyMMdd}.txt"), $"[{DateTime.Now:HH:mm:ss}] {ex}\n\n");
        }
        catch
        {
            // bỏ qua
        }
    }
}
