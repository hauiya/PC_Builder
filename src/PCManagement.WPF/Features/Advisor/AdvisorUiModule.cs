using Microsoft.Extensions.DependencyInjection;
using PCManagement.WPF.Features.Advisor.ViewModels;

namespace PCManagement.WPF.Features.Advisor;

/// <summary>Đăng ký ViewModel của module Advisor (Tư vấn: REC + ghép thủ công: CMP).</summary>
public static class AdvisorUiModule
{
    public static IServiceCollection AddAdvisorUi(this IServiceCollection services)
    {
        // Singleton: quay lại màn Tư vấn vẫn còn 3 phương án đang tư vấn
        services.AddSingleton<TuVanCauHinhViewModel>();
        // Singleton: rời màn rồi quay lại vẫn giữ cấu hình đang ghép dở
        services.AddSingleton<GhepThuCongViewModel>();
        return services;
    }
}
