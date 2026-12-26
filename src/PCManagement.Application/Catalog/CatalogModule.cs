using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Services;

namespace PCManagement.Application.Catalog;

/// <summary>Đăng ký DI module Danh mục – chủ module: CAT.</summary>
public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        services.AddTransient<ILinhKienService, LinhKienService>();
        services.AddTransient<IDanhMucService, DanhMucService>();
        services.AddTransient<IBaoCaoTonKhoService, BaoCaoTonKhoService>();
        return services;
    }
}
