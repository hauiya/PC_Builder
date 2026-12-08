using Microsoft.Extensions.DependencyInjection;
using PCManagement.WPF.Features.Advisor.ViewModels;

namespace PCManagement.WPF.Features.Advisor;

/// <summary>Đăng ký ViewModel của module Advisor (chủ module tự thêm, không sửa file của người khác).</summary>
public static class AdvisorUiModule
{
    public static IServiceCollection AddAdvisorUi(this IServiceCollection services)
    {
        services.AddTransient<TuVanCauHinhViewModel>();
        return services;
    }
}
