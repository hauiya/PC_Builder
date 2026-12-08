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
        _navigation.CurrentViewModelChanged += () =>
        {
            OnPropertyChanged(nameof(CurrentViewModel));
            DongBoMucSidebar();
        };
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
        if (value is not null && !_dangDongBo)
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

    /// <summary>
    /// Màn đang mở thuộc module nào (theo namespace Features.&lt;Module&gt;) thì sáng mục sidebar đó,
    /// không điều hướng lại. Ví dụ: Tư vấn → Tạo báo giá thì sidebar chuyển sang "Báo giá".
    /// </summary>
    private void DongBoMucSidebar()
    {
        var ns = CurrentViewModel?.GetType().Namespace ?? "";
        var muc = MucDieuHuongs.FirstOrDefault(m => m.ViewModelType == CurrentViewModel?.GetType())
                  ?? MucDieuHuongs.FirstOrDefault(m => ns.StartsWith(Module(m.ViewModelType.Namespace), StringComparison.Ordinal));
        if (muc is null || muc == MucDangChon) return;
        _dangDongBo = true;
        MucDangChon = muc;
        _dangDongBo = false;
    }

    private static string Module(string? ns)
    {
        // PCManagement.WPF.Features.Quotation.ViewModels → PCManagement.WPF.Features.Quotation
        var p = (ns ?? "").Split('.');
        return p.Length >= 4 ? string.Join('.', p.Take(4)) : ns ?? "";
    }

    private bool _dangDongBo;

    public Task KhoiDongAsync()
    {
        MucDangChon = MucDieuHuongs[0];
        return Task.CompletedTask;
    }
}
