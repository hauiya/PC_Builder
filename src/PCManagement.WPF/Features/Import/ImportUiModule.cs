using Microsoft.Extensions.DependencyInjection;
using PCManagement.WPF.Features.Import.ViewModels;

namespace PCManagement.WPF.Features.Import;

/// <summary>Đăng ký ViewModel của module Import (chủ module tự thêm, không sửa file của người khác).</summary>
public static class ImportUiModule
{
    public static IServiceCollection AddImportUi(this IServiceCollection services)
    {
        services.AddTransient<ImportWizardViewModel>();
        return services;
    }
}
