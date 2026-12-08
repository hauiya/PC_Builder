using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Import.Abstractions;
using PCManagement.Application.Import.Services;

namespace PCManagement.Application.Import;

/// <summary>Đăng ký DI module Nhập dữ liệu – chủ module: IMP.</summary>
public static class ImportModule
{
    public static IServiceCollection AddImportModule(this IServiceCollection services)
    {
        services.AddTransient<IImportService, ImportService>();
        return services;
    }
}
