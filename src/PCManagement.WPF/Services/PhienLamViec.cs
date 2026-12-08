using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.WPF.Shell;

namespace PCManagement.WPF.Services;

/// <summary>★ LEAD. Hiện cửa sổ đăng nhập khi mở ứng dụng và khi đăng xuất.</summary>
public class PhienLamViec(IServiceProvider services)
{
    /// <summary>true nếu đăng nhập thành công; false nếu người dùng đóng cửa sổ đăng nhập.</summary>
    public bool HienDangNhap()
    {
        var w = services.GetRequiredService<LoginWindow>();
        return w.ShowDialog() == true;
    }

    public async Task DangXuatAsync()
    {
        services.GetRequiredService<IAuthService>().DangXuat();
        var main = services.GetRequiredService<MainWindow>();
        main.Hide();
        if (HienDangNhap())
        {
            await services.GetRequiredService<MainViewModel>().KhoiDongAsync();
            main.Show();
        }
        else
        {
            System.Windows.Application.Current.Shutdown();
        }
    }
}
