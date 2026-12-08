using Microsoft.Extensions.DependencyInjection;
using PCManagement.WPF.Features.Quotation.ViewModels;

namespace PCManagement.WPF.Features.Quotation;

/// <summary>Đăng ký ViewModel của module Quotation.</summary>
public static class QuotationUiModule
{
    public static IServiceCollection AddQuotationUi(this IServiceCollection services)
    {
        // Singleton: quay lại danh sách vẫn giữ bộ lọc
        services.AddSingleton<LichSuBaoGiaViewModel>();
        services.AddTransient<BaoGiaEditViewModel>();
        return services;
    }
}
