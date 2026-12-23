using CommunityToolkit.Mvvm.ComponentModel;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Infrastructure.KetNoi;

namespace PCManagement.WPF.Common;

/// <summary>Lớp cha của mọi ViewModel màn hình: trạng thái bận + thông báo lỗi.</summary>
public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _thongBaoLoi;

    /// <summary>
    /// Chạy một tác vụ async: bật IsBusy, bắt exception và hiển thị qua ThongBaoLoi.
    /// Dùng trong các [RelayCommand] để không phải lặp lại try/catch.
    /// </summary>
    protected async Task ChayAsync(Func<Task> tacVu)
    {
        try
        {
            IsBusy = true;
            ThongBaoLoi = null;
            await tacVu();
        }
        catch (BusinessException ex)
        {
            ThongBaoLoi = ex.Message;
        }
        catch (Exception ex)
        {
            App.GhiLog(ex);
            ThongBaoLoi = LoiKetNoi.DienGiai(ex) ?? "Đã xảy ra lỗi: " + ex.GetBaseException().Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}

/// <summary>ViewModel cần nhận tham số / tải dữ liệu khi được điều hướng tới.</summary>
public interface INavigationAware
{
    Task OnNavigatedToAsync(object? thamSo);
}
