using Microsoft.Extensions.DependencyInjection;
using PCManagement.WPF.Features.Quotation.ViewModels;

namespace PCManagement.WPF.Features.Quotation;

/// <summary>Đăng ký ViewModel của module Quotation (chủ module tự thêm, không sửa file của người khác).</summary>
public static class QuotationUiModule
{
    public static IServiceCollection AddQuotationUi(this IServiceCollection services)
    {
        services.AddTransient<LichSuBaoGiaViewModel>();
        return services;
    }
}
