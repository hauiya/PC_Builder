using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Quotation.Abstractions;
using PCManagement.Application.Quotation.Services;

namespace PCManagement.Application.Quotation;

/// <summary>Đăng ký DI module Báo giá – chủ module: QUO.</summary>
public static class QuotationModule
{
    public static IServiceCollection AddQuotationModule(this IServiceCollection services)
    {
        services.AddTransient<IBaoGiaService, BaoGiaService>();
        return services;
    }
}
