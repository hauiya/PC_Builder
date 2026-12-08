using Microsoft.Extensions.DependencyInjection;
using PCManagement.WPF.Features.Catalog.ViewModels;

namespace PCManagement.WPF.Features.Catalog;

/// <summary>Đăng ký ViewModel của module Catalog (chủ module tự thêm, không sửa file của người khác).</summary>
public static class CatalogUiModule
{
    public static IServiceCollection AddCatalogUi(this IServiceCollection services)
    {
        services.AddTransient<LinhKienListViewModel>();
        return services;
    }
}
