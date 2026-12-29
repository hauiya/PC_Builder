using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Recommendation.Abstractions;
using PCManagement.Application.Recommendation.Services;

namespace PCManagement.Application.Recommendation;

/// <summary>Đăng ký DI module Đề xuất – chủ module: REC.</summary>
public static class RecommendationModule
{
    public static IServiceCollection AddRecommendationModule(this IServiceCollection services)
    {
        services.AddTransient<IRecommendationService, RecommendationService>();
        services.AddTransient<IHoSoNhuCauService, HoSoNhuCauService>();
        services.AddTransient<ISoSanhCauHinhService, SoSanhCauHinhService>();
        return services;
    }
}
