using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Services;

namespace PCManagement.Application.Settings;

/// <summary>Đăng ký DI module Cài đặt + Dashboard – chủ module: LEAD/UI.</summary>
public static class SettingsModule
{
    public static IServiceCollection AddSettingsModule(this IServiceCollection services)
    {
        services.AddTransient<IDashboardService, DashboardService>();
        services.AddTransient<IBaoCaoDoanhSoService, BaoCaoDoanhSoService>();
        services.AddTransient<ICaiDatService, CaiDatService>();
        services.AddTransient<IAuthService, AuthService>();
        return services;
    }
}
