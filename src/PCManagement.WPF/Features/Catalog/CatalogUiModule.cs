using Microsoft.Extensions.DependencyInjection;
using PCManagement.WPF.Features.Catalog.ViewModels;

namespace PCManagement.WPF.Features.Catalog;

/// <summary>Đăng ký ViewModel của module Catalog (chủ module tự thêm, không sửa file của người khác).</summary>
public static class CatalogUiModule
{
    public static IServiceCollection AddCatalogUi(this IServiceCollection services)
    {
        // Singleton: quay lại từ màn chi tiết vẫn giữ nhóm, từ khóa và bộ lọc.
        services.AddSingleton<LinhKienListViewModel>();
        services.AddTransient<LinhKienDetailViewModel>();
        services.AddTransient<LinhKienEditViewModel>();
        return services;
    }
}
