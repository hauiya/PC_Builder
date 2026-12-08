using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.WPF.Shell;

namespace PCManagement.WPF.Services;

/// <summary>
/// ★ LEAD. Hiện cửa sổ đăng nhập khi mở ứng dụng và khi đăng xuất.
/// MainWindow (Singleton) được tạo một lần lúc khởi động rồi chỉ ẩn/hiện, không tạo mới.
/// </summary>
public class PhienLamViec(IServiceProvider services)
{
    /// <summary>true nếu đăng nhập thành công; false nếu người dùng bấm Thoát/đóng cửa sổ đăng nhập.</summary>
    public bool HienDangNhap()
    {
        var w = services.GetRequiredService<LoginWindow>();
        return w.ShowDialog() == true;
    }

    /// <summary>
    /// Ẩn màn hình chính, hiện Đăng nhập dạng hộp thoại.
    /// Đúng → tải lại màn hình chính theo người dùng mới rồi hiện lại; Thoát → tắt ứng dụng.
    /// </summary>
    public async Task YeuCauDangNhapAsync()
    {
        var main = services.GetRequiredService<MainWindow>();
        main.Hide();
        if (!HienDangNhap())
        {
            System.Windows.Application.Current.Shutdown();
            return;
        }
        await services.GetRequiredService<MainViewModel>().KhoiDongAsync();
        main.Show();
        main.Activate();
    }

    public async Task DangXuatAsync()
    {
        if (!services.GetRequiredService<IDialogService>().XacNhan("Đăng xuất khỏi phần mềm?"))
            return;
        services.GetRequiredService<IAuthService>().DangXuat();
        await YeuCauDangNhapAsync(); // ẩn màn hình chính, hiện lại Đăng nhập
    }
}
