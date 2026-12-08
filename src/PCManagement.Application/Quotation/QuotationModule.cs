using Microsoft.Extensions.DependencyInjection;

namespace PCManagement.Application.Quotation;

/// <summary>Đăng ký DI module Báo giá – chủ module: QUO.</summary>
public static class QuotationModule
{
    public static IServiceCollection AddQuotationModule(this IServiceCollection services)
    {
        // GĐ6: services.AddTransient<IBaoGiaService, BaoGiaService>();
        return services;
    }
}
