using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Rules;
using PCManagement.Application.Compatibility.Services;

namespace PCManagement.Application.Compatibility;

/// <summary>Đăng ký DI module Tương thích – chủ module: CMP. Thêm quy tắc mới = thêm 1 dòng ở đây.</summary>
public static class CompatibilityModule
{
    public static IServiceCollection AddCompatibilityModule(this IServiceCollection services)
    {
        // Quy tắc không có trạng thái → Singleton
        services.AddSingleton<ICompatibilityRule, R1_SocketRule>();
        services.AddSingleton<ICompatibilityRule, R2_ChipsetBiosRule>();
        services.AddSingleton<ICompatibilityRule, R3_LoaiRamRule>();
        services.AddSingleton<ICompatibilityRule, R4_KheVaDungLuongRamRule>();
        services.AddSingleton<ICompatibilityRule, R5_CongSuatNguonRule>();
        services.AddSingleton<ICompatibilityRule, R6_KichThuocCaseRule>();
        services.AddSingleton<ICompatibilityRule, R7_TanNhietSocketRule>();
        services.AddSingleton<ICompatibilityRule, R8_LuuTruRule>();
        services.AddSingleton<ICompatibilityRule, R9_CanBangRule>();

        services.AddSingleton<ICompatibilityEngine, CompatibilityEngine>();
        services.AddTransient<IBoiCanhKiemTraProvider, BoiCanhKiemTraProvider>();
        return services;
    }
}
