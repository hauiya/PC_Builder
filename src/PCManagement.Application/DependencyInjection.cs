using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Catalog;
using PCManagement.Application.Compatibility;
using PCManagement.Application.Import;
using PCManagement.Application.Quotation;
using PCManagement.Application.Recommendation;
using PCManagement.Application.Settings;

namespace PCManagement.Application;

/// <summary>
/// ★ LEAD. Gọi đăng ký DI của 6 module. Thành viên KHÔNG sửa file này,
/// mà thêm đăng ký vào file &lt;Module&gt;Module.cs của mình.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddCatalogModule();
        services.AddCompatibilityModule();
        services.AddRecommendationModule();
        services.AddQuotationModule();
        services.AddImportModule();
        services.AddSettingsModule();
        return services;
    }
}
