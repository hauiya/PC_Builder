using Microsoft.Extensions.DependencyInjection;
using PCManagement.WPF.Features.Settings.ViewModels;

namespace PCManagement.WPF.Features.Settings;

/// <summary>Đăng ký ViewModel của module Settings.</summary>
public static class SettingsUiModule
{
    public static IServiceCollection AddSettingsUi(this IServiceCollection services)
    {
        services.AddTransient<CaiDatViewModel>();
        services.AddTransient<HoSoNhuCauViewModel>();
        services.AddTransient<TaiKhoanViewModel>();
        return services;
    }
}
