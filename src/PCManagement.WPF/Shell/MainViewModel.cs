using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Common.Abstractions;
using PCManagement.WPF.Features.Advisor.ViewModels;
using PCManagement.WPF.Features.Catalog.ViewModels;
using PCManagement.WPF.Features.Dashboard;
using PCManagement.WPF.Features.Import.ViewModels;
using PCManagement.WPF.Features.Quotation.ViewModels;
using PCManagement.WPF.Features.Settings.ViewModels;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Shell;

/// <summary>★ LEAD. ViewModel cửa sổ chính: sidebar + vùng nội dung.</summary>
public partial class MainViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public MainViewModel(INavigationService navigation, INguoiDungHienTai nguoiDung)
    {
        _navigation = navigation;
        TenNguoiDung = nguoiDung.HoTen;
        _navigation.CurrentViewModelChanged += () => OnPropertyChanged(nameof(CurrentViewModel));
    }

    // Glyph của font Segoe Fluent Icons / Segoe MDL2 Assets
    public ObservableCollection<MucDieuHuong> MucDieuHuongs { get; } =
    [
        new("Tổng quan", "", typeof(DashboardViewModel)),
        new("Danh mục", "", typeof(LinhKienListViewModel)),
        new("Tư vấn cấu hình", "", typeof(TuVanCauHinhViewModel)),
        new("Báo giá", "", typeof(LichSuBaoGiaViewModel)),
        new("Nhập dữ liệu", "", typeof(ImportWizardViewModel)),
        new("Cài đặt", "", typeof(CaiDatViewModel)),
    ];

    public string TenNguoiDung { get; }

    public object? CurrentViewModel => _navigation.CurrentViewModel;

    [ObservableProperty]
    private MucDieuHuong? _mucDangChon;

    partial void OnMucDangChonChanged(MucDieuHuong? value)
    {
        if (value is not null)
        {
            _ = _navigation.NavigateToAsync(value.ViewModelType);
        }
    }

    /// <summary>Bấm vào mục sidebar (kể cả mục đang chọn) → mở trang đầu của mục đó.</summary>
    [RelayCommand]
    private void ChonMuc(MucDieuHuong muc)
    {
        if (MucDangChon == muc)
            _ = _navigation.NavigateToAsync(muc.ViewModelType);
        else
            MucDangChon = muc;
    }

    public Task KhoiDongAsync()
    {
        MucDangChon = MucDieuHuongs[0];
        return Task.CompletedTask;
    }
}
