using Microsoft.Extensions.DependencyInjection;

namespace PCManagement.Application.Import;

/// <summary>Đăng ký DI module Nhập dữ liệu – chủ module: IMP.</summary>
public static class ImportModule
{
    public static IServiceCollection AddImportModule(this IServiceCollection services)
    {
        // GĐ3: services.AddTransient<IImportService, ImportService>();
        return services;
    }
}
