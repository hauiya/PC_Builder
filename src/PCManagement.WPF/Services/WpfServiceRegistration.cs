using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Common.Abstractions;
using PCManagement.WPF.Features.Advisor;
using PCManagement.WPF.Features.Catalog;
using PCManagement.WPF.Features.Dashboard;
using PCManagement.WPF.Features.Import;
using PCManagement.WPF.Features.Quotation;
using PCManagement.WPF.Features.Settings;
using PCManagement.WPF.Shell;

namespace PCManagement.WPF.Services;

/// <summary>Đăng ký dịch vụ giao diện + gọi đăng ký ViewModel của từng module.</summary>
public static class WpfServiceRegistration
{
    public static IServiceCollection AddWpf(this IServiceCollection services)
    {
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IFilePickerService, FilePickerService>();
        services.AddSingleton<NguoiDungHienTai>();
        services.AddSingleton<IPhienDangNhap>(sp => sp.GetRequiredService<NguoiDungHienTai>());
        services.AddSingleton<INguoiDungHienTai>(sp => sp.GetRequiredService<NguoiDungHienTai>());
        services.AddSingleton<PhienLamViec>();
        services.AddSingleton<KetNoiDuLieu>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<LoginWindow>();
        services.AddSingleton<CuaSoGoCaiDat>();
        services.AddTransient<GoCaiDatViewModel>();
        services.AddTransient<GoCaiDatWindow>();

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        services.AddDashboardUi();
        services.AddCatalogUi();
        services.AddAdvisorUi();
        services.AddQuotationUi();
        services.AddImportUi();
        services.AddSettingsUi();
        return services;
    }
}
