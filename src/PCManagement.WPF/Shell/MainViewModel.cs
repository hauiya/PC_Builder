using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Domain.Enums;
using PCManagement.WPF.Features.Advisor.ViewModels;
using PCManagement.WPF.Features.Catalog.ViewModels;
using PCManagement.WPF.Features.Dashboard;
using PCManagement.WPF.Features.Import.ViewModels;
using PCManagement.WPF.Features.Quotation.ViewModels;
using PCManagement.WPF.Features.Settings.ViewModels;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Shell;

/// <summary>ViewModel cửa sổ chính: sidebar (theo quyền) + vùng nội dung + phiên đăng nhập.</summary>
public partial class MainViewModel : ObservableObject
{
    // Glyph của font Segoe Fluent Icons / Segoe MDL2 Assets
    private static readonly MucDieuHuong[] TatCaMuc =
    [
        new("Tổng quan", "", typeof(DashboardViewModel)),
        new("Danh mục", "", typeof(LinhKienListViewModel)),
        new("Tư vấn cấu hình", "", typeof(TuVanCauHinhViewModel)),
        new("Báo giá", "", typeof(LichSuBaoGiaViewModel)),
        new("Nhập dữ liệu", "", typeof(ImportWizardViewModel)),
        new("Cài đặt", "", typeof(CaiDatViewModel)),
    ];

    private readonly INavigationService _navigation;
    private readonly IPhienDangNhap _phien;
    private readonly PhienLamViec _phienLamViec;
    private bool _dangDongBo;

    public MainViewModel(INavigationService navigation, IPhienDangNhap phien, PhienLamViec phienLamViec)
    {
        _navigation = navigation;
        _phien = phien;
        _phienLamViec = phienLamViec;
        _navigation.CurrentViewModelChanged += () =>
        {
            OnPropertyChanged(nameof(CurrentViewModel));
            DongBoMucSidebar();
        };
    }

    /// <summary>Mục sidebar theo quyền: nhân viên không thấy Cài đặt.</summary>
    public ObservableCollection<MucDieuHuong> MucDieuHuongs { get; } = [];

    [ObservableProperty] private string _tenNguoiDung = "";
    [ObservableProperty] private string _vaiTro = "";
    /// <summary>Số người chờ cấp lại mật khẩu, hiện trên nút Tài khoản. PhienLamViec cập nhật.</summary>
    [ObservableProperty] private int _soYeuCauMatKhau;
    [ObservableProperty] private MucDieuHuong? _mucDangChon;

    public object? CurrentViewModel => _navigation.CurrentViewModel;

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

    [RelayCommand]
    private Task MoTaiKhoanAsync() => _navigation.NavigateToAsync<TaiKhoanViewModel>();

    [RelayCommand]
    private Task DangXuatAsync() => _phienLamViec.DangXuatAsync();

    /// <summary>
    /// Màn đang mở thuộc module nào (theo namespace Features.&lt;Module&gt;) thì sáng mục sidebar đó,
    /// không điều hướng lại. Ví dụ: Tư vấn → Tạo báo giá thì sidebar chuyển sang "Báo giá".
    /// </summary>
    private void DongBoMucSidebar()
    {
        var ns = CurrentViewModel?.GetType().Namespace ?? "";
        // Tài khoản mở từ khu người dùng cuối sidebar, không thuộc mục nào (nhân viên cũng vào được)
        var muc = CurrentViewModel is TaiKhoanViewModel ? null
                  : MucDieuHuongs.FirstOrDefault(m => m.ViewModelType == CurrentViewModel?.GetType())
                    ?? MucDieuHuongs.FirstOrDefault(m => ns.StartsWith(Module(m.ViewModelType.Namespace), StringComparison.Ordinal));
        if (muc == MucDangChon) return;
        _dangDongBo = true;
        MucDangChon = muc;   // null khi mở màn không thuộc sidebar (ví dụ Tài khoản)
        _dangDongBo = false;
    }

    private static string Module(string? ns)
    {
        // PCManagement.WPF.Features.Quotation.ViewModels → PCManagement.WPF.Features.Quotation
        var p = (ns ?? "").Split('.');
        return p.Length >= 4 ? string.Join('.', p.Take(4)) : ns ?? "";
    }

    /// <summary>Gọi sau mỗi lần đăng nhập: cập nhật tên, quyền, sidebar rồi mở Tổng quan.</summary>
    public Task KhoiDongAsync()
    {
        TenNguoiDung = _phien.HoTen;
        VaiTro = _phien.VaiTro.Ten();
        SoYeuCauMatKhau = 0;
        _dangDongBo = true;
        MucDangChon = null;
        MucDieuHuongs.Clear();
        foreach (var m in TatCaMuc.Where(m => _phien.VaiTro.TuQuanLyTroLen() || m.ViewModelType != typeof(CaiDatViewModel)))
            MucDieuHuongs.Add(m);
        _dangDongBo = false;
        MucDangChon = MucDieuHuongs[0];
        return Task.CompletedTask;
    }
}
