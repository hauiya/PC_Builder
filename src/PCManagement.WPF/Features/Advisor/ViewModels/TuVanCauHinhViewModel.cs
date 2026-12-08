using CommunityToolkit.Mvvm.Input;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Advisor.ViewModels;

/// <summary>Màn Tư vấn cấu hình. GĐ5 (REC) sẽ thêm đề xuất tự động 3 mức; hiện có lối vào ghép thủ công (CMP).</summary>
public partial class TuVanCauHinhViewModel(INavigationService navigation) : BaseViewModel, INavigationAware
{
    public Task OnNavigatedToAsync(object? thamSo) => Task.CompletedTask;

    [RelayCommand]
    private Task MoGhepThuCongAsync() => navigation.NavigateToAsync<GhepThuCongViewModel>();
}
