using Microsoft.Extensions.DependencyInjection;

namespace PCManagement.Application.Recommendation;

/// <summary>Đăng ký DI module Đề xuất – chủ module: REC.</summary>
public static class RecommendationModule
{
    public static IServiceCollection AddRecommendationModule(this IServiceCollection services)
    {
        // GĐ5: services.AddTransient<IRecommendationService, RecommendationService>();
        // GĐ5: services.AddTransient<IHoSoNhuCauService, HoSoNhuCauService>();
        return services;
    }
}
