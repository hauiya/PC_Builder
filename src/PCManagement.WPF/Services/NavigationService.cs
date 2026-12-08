using Microsoft.Extensions.DependencyInjection;
using PCManagement.WPF.Common;

namespace PCManagement.WPF.Services;

public interface INavigationService
{
    object? CurrentViewModel { get; }
    event Action? CurrentViewModelChanged;

    /// <summary>Mở màn hình theo kiểu ViewModel. View tương ứng được chọn qua DataTemplate.</summary>
    Task NavigateToAsync<TViewModel>(object? thamSo = null) where TViewModel : class;
    Task NavigateToAsync(Type viewModelType, object? thamSo = null);
}

/// <summary>Điều hướng kiểu ViewModel-first. ★ LEAD.</summary>
public class NavigationService(IServiceProvider services) : INavigationService
{
    public object? CurrentViewModel { get; private set; }
    public event Action? CurrentViewModelChanged;

    public Task NavigateToAsync<TViewModel>(object? thamSo = null) where TViewModel : class
        => NavigateToAsync(typeof(TViewModel), thamSo);

    public async Task NavigateToAsync(Type viewModelType, object? thamSo = null)
    {
        var vm = services.GetRequiredService(viewModelType);
        CurrentViewModel = vm;
        CurrentViewModelChanged?.Invoke();
        if (vm is INavigationAware aware)
        {
            await aware.OnNavigatedToAsync(thamSo);
        }
    }
}
