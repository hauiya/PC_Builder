using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.WPF.Common;

namespace PCManagement.WPF.Features.Dashboard;

public partial class DashboardViewModel(IDashboardService dashboardService) : BaseViewModel, INavigationAware
{
    [ObservableProperty]
    private DashboardDto? _tongQuan;

    public Task OnNavigatedToAsync(object? thamSo) => TaiLaiAsync();

    [RelayCommand]
    private Task TaiLaiAsync() => ChayAsync(async () =>
    {
        TongQuan = await dashboardService.LayTongQuanAsync();
    });
}
