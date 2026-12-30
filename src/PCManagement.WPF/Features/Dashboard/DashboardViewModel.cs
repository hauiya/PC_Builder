using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Enums;
using PCManagement.WPF.Common;
using PCManagement.WPF.Features.Advisor.ViewModels;
using PCManagement.WPF.Features.Catalog.ViewModels;
using PCManagement.WPF.Features.Import.ViewModels;
using PCManagement.WPF.Features.Quotation.ViewModels;
using PCManagement.WPF.Features.Settings.ViewModels;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Dashboard;

/// <summary>Một việc cần chú ý trên Tổng quan (bấm để đi tới màn xử lý).</summary>
public record ViecCanChuY(string NoiDung, string MucDo, Type? ManHinh, object? ThamSo = null);

/// <summary>Một tháng trong ô chọn tháng của báo cáo doanh số.</summary>
public record ThangBaoCao(string Ten, DateTime Thang);

public partial class DashboardViewModel(
    IDashboardService dashboardService,
    IAuthService authService,
    IPhienDangNhap phien,
    INavigationService navigation,
    IBaoCaoDoanhSoService baoCaoDoanhSo,
    IDuLieuCoSanService duLieuCoSan,
    IFilePickerService filePicker,
    IDialogService dialog) : BaseViewModel, INavigationAware
{
    [ObservableProperty] private DashboardDto? _tongQuan;
    [ObservableProperty] private string _loiChao = "";

    public ObservableCollection<ViecCanChuY> ViecCanChuYs { get; } = [];

    public Task OnNavigatedToAsync(object? thamSo) => TaiLaiAsync();

    [RelayCommand]
    private Task TaiLaiAsync() => ChayAsync(async () =>
    {
        var gio = DateTime.Now.Hour;
        LoiChao = $"{(gio < 11 ? "Chào buổi sáng" : gio < 14 ? "Chào buổi trưa" : gio < 18 ? "Chào buổi chiều" : "Chào buổi tối")}, {phien.HoTen}!";
        var tq = await dashboardService.LayTongQuanAsync();
        TongQuan = tq;

        ViecCanChuYs.Clear();
        if (await authService.DangDungMatKhauMacDinhAsync())
            ViecCanChuYs.Add(new("Tài khoản đang dùng mật khẩu mặc định – hãy đổi mật khẩu.", "Loi", typeof(TaiKhoanViewModel)));
        if (phien.VaiTro.TuQuanLyTroLen())
        {
            if (!await authService.CoChuCuaHangAsync())
                ViecCanChuYs.Add(new("Cửa hàng chưa có tài khoản Chủ cửa hàng – cần tạo thì mới thêm Quản lý, sửa hoặc khóa được tài khoản.", "CanhBao", typeof(TaiKhoanViewModel)));
            if ((await authService.KiemTraPhienAsync()).SoYeuCauMatKhau is > 0 and var soNguoi)
                ViecCanChuYs.Add(new($"{soNguoi} người quên mật khẩu, đang chờ cấp lại.", "CanhBao", typeof(TaiKhoanViewModel)));
            if (tq.ChuaCoTenCuaHang)
                ViecCanChuYs.Add(new("Chưa nhập tên, địa chỉ, số điện thoại cửa hàng để in trên báo giá.", "CanhBao", typeof(CaiDatViewModel)));
            if (await duLieuCoSan.DemAsync() is { TuBanCu: true, SoLuong: > 0 and var soMau })
                ViecCanChuYs.Add(new($"Danh mục còn {soMau} linh kiện mẫu do bản cũ tự nạp – xóa ở Cài đặt để chỉ còn dữ liệu của cửa hàng.", "ThongTin", typeof(CaiDatViewModel)));
            if (tq.LanSaoLuuCuoi is null)
                ViecCanChuYs.Add(new("Chưa sao lưu dữ liệu lần nào.", "CanhBao", typeof(CaiDatViewModel)));
            else if ((DateTime.Now - tq.LanSaoLuuCuoi.Value).TotalDays > 7)
                ViecCanChuYs.Add(new($"Đã {(int)(DateTime.Now - tq.LanSaoLuuCuoi.Value).TotalDays} ngày chưa sao lưu dữ liệu.", "CanhBao", typeof(CaiDatViewModel)));
        }
        if (tq is { SoLinhKien: 0, SoLinhKienChoBoSung: 0 })
            ViecCanChuYs.Add(new("Danh mục đang trống – thêm linh kiện đầu tiên, hoặc đưa cả bảng giá vào ở mục Nhập dữ liệu.", "ThongTin", typeof(LinhKienListViewModel)));
        if (tq.SoLinhKienChoBoSung > 0)
            ViecCanChuYs.Add(new($"{tq.SoLinhKienChoBoSung} linh kiện mới nhập từ file đang ẩn, chờ bổ sung thông số.", "CanhBao", typeof(LinhKienListViewModel)));
        if (tq.SoBaoGiaSapHetHan > 0)
            ViecCanChuYs.Add(new($"{tq.SoBaoGiaSapHetHan} báo giá đã gửi khách sắp / đã hết hiệu lực – nên liên hệ lại khách.", "CanhBao", typeof(LichSuBaoGiaViewModel)));
        if (tq.SoLinhKienHetHang > 0)
            ViecCanChuYs.Add(new($"{tq.SoLinhKienHetHang} linh kiện hết hàng: {string.Join(", ", tq.LinhKienHetHang)}{(tq.SoLinhKienHetHang > 5 ? "…" : "")}",
                "ThongTin", typeof(LinhKienListViewModel)));
        OnPropertyChanged(nameof(KhongCoViec));
    });

    // ================= Báo cáo doanh số =================
    /// <summary>12 tháng gần nhất, tháng này đứng đầu.</summary>
    public IReadOnlyList<ThangBaoCao> CacThang { get; } = TaoCacThang();
    [ObservableProperty] private int _viTriThang;

    private static List<ThangBaoCao> TaoCacThang()
    {
        var thangNay = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        return Enumerable.Range(0, 12).Select(i => thangNay.AddMonths(-i))
            .Select(t => new ThangBaoCao($"Tháng {t:MM/yyyy}", t)).ToList();
    }

    [RelayCommand]
    private Task XuatDoanhSoPdfAsync() => XuatDoanhSoAsync(".pdf", baoCaoDoanhSo.XuatPdfAsync);

    [RelayCommand]
    private Task XuatDoanhSoExcelAsync() => XuatDoanhSoAsync(".xlsx", baoCaoDoanhSo.XuatExcelAsync);

    private Task XuatDoanhSoAsync(string duoi, Func<DateTime, string, CancellationToken, Task> xuat) => ChayAsync(() =>
    {
        var thang = CacThang[ViTriThang].Thang;
        return XuatBaoCao.LuuAsync(filePicker, dialog, $"DoanhSo_{thang:yyyy-MM}", duoi, file => xuat(thang, file, default));
    });

    public bool KhongCoViec => ViecCanChuYs.Count == 0;

    [RelayCommand]
    private Task XuLyAsync(ViecCanChuY? viec)
        => viec?.ManHinh is null ? Task.CompletedTask : navigation.NavigateToAsync(viec.ManHinh, viec.ThamSo);

    [RelayCommand]
    private Task MoBaoGiaAsync(BaoGiaGanDayDto? bg)
        => bg is null ? Task.CompletedTask : navigation.NavigateToAsync<BaoGiaEditViewModel>(bg.MaBG);

    [RelayCommand] private Task TuVanAsync() => navigation.NavigateToAsync<TuVanCauHinhViewModel>();
    [RelayCommand] private Task BaoGiaMoiAsync() => navigation.NavigateToAsync<BaoGiaEditViewModel>();
    [RelayCommand] private Task NhapBangGiaAsync() => navigation.NavigateToAsync<ImportWizardViewModel>();
}
