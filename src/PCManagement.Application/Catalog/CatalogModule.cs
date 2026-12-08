using Microsoft.Extensions.DependencyInjection;

namespace PCManagement.Application.Catalog;

/// <summary>Đăng ký DI module Danh mục – chủ module: CAT.</summary>
public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        // GĐ2: services.AddTransient<ILinhKienService, LinhKienService>();
        // GĐ2: services.AddTransient<IDanhMucService, DanhMucService>();
        return services;
    }
}
