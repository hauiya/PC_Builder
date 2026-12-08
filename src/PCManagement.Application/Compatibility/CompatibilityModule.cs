using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Compatibility.Abstractions;

namespace PCManagement.Application.Compatibility;

/// <summary>Đăng ký DI module Tương thích – chủ module: CMP.</summary>
public static class CompatibilityModule
{
    public static IServiceCollection AddCompatibilityModule(this IServiceCollection services)
    {
        // GĐ4: đăng ký 9 quy tắc (Singleton vì không có trạng thái), ví dụ:
        // services.AddSingleton<ICompatibilityRule, R1_SocketRule>();
        services.AddSingleton<ICompatibilityEngine, CompatibilityEngine>();
        return services;
    }
}
