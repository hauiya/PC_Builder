using CommunityToolkit.Mvvm.Input;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Settings.ViewModels;

/// <summary>Màn Cài đặt. GĐ5: hồ sơ nhu cầu; GĐ7: thông tin cửa hàng, sao lưu.</summary>
public partial class CaiDatViewModel(INavigationService navigation) : BaseViewModel, INavigationAware
{
    public Task OnNavigatedToAsync(object? thamSo) => Task.CompletedTask;

    [RelayCommand]
    private Task MoHoSoNhuCauAsync() => navigation.NavigateToAsync<HoSoNhuCauViewModel>();
}
