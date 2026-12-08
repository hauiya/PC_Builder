using Microsoft.Extensions.DependencyInjection;

namespace PCManagement.WPF.Features.Dashboard;

public static class DashboardUiModule
{
    public static IServiceCollection AddDashboardUi(this IServiceCollection services)
    {
        services.AddTransient<DashboardViewModel>();
        return services;
    }
}
