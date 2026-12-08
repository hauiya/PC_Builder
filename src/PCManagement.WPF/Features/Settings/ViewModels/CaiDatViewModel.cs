using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Settings.ViewModels;

/// <summary>Cài đặt: thông tin cửa hàng in trên báo giá, tham số đề xuất / báo giá. (Sao lưu: GĐ7.)</summary>
public partial class CaiDatViewModel(
    ICaiDatService caiDatService,
    IImageStorage imageStorage,
    IFilePickerService filePicker,
    INavigationService navigation) : BaseViewModel, INavigationAware
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    [ObservableProperty] private string _tenCuaHang = "";
    [ObservableProperty] private string _diaChi = "";
    [ObservableProperty] private string _soDienThoai = "";
    [ObservableProperty] private string? _logo;
    [ObservableProperty] private string? _logoHienThi;
    [ObservableProperty] private string _thueVAT = "10";
    [ObservableProperty] private string _hieuLucNgay = "7";
    [ObservableProperty] private string _tyLeCaoCap = "30";
    [ObservableProperty] private string _heSoDuPhongNguon = "1.3";
    [ObservableProperty] private string? _thongBaoThanhCong;

    public Task OnNavigatedToAsync(object? thamSo) => ChayAsync(async () =>
    {
        var cd = await caiDatService.LayAsync();
        TenCuaHang = cd.TenCuaHang;
        DiaChi = cd.DiaChi;
        SoDienThoai = cd.SoDienThoai;
        Logo = cd.Logo;
        LogoHienThi = imageStorage.LayDuongDanDayDu(cd.Logo);
        ThueVAT = cd.ThueVAT.ToString("0.##", Inv);
        HieuLucNgay = cd.HieuLucBaoGiaNgay.ToString(Inv);
        TyLeCaoCap = cd.TyLeCaoCap.ToString("0.##", Inv);
        HeSoDuPhongNguon = cd.HeSoDuPhongNguon.ToString("0.##", Inv);
        ThongBaoThanhCong = null;
    });

    private static decimal DocSo(string text, string ten)
        => decimal.TryParse(text?.Replace(',', '.'), NumberStyles.Number, Inv, out var v) ? v : throw new ValidationException($"{ten} phải là số.");

    [RelayCommand]
    private Task LuuAsync() => ChayAsync(async () =>
    {
        ThongBaoThanhCong = null;
        await caiDatService.LuuAsync(new CaiDatCuaHangDto
        {
            TenCuaHang = TenCuaHang, DiaChi = DiaChi, SoDienThoai = SoDienThoai, Logo = Logo,
            ThueVAT = DocSo(ThueVAT, "VAT"),
            HieuLucBaoGiaNgay = NhapLieu.DocSoNguyen(HieuLucNgay, "Số ngày hiệu lực"),
            TyLeCaoCap = DocSo(TyLeCaoCap, "Tỷ lệ mức Cao cấp"),
            HeSoDuPhongNguon = DocSo(HeSoDuPhongNguon, "Hệ số dự phòng nguồn"),
        });
        ThongBaoThanhCong = "Đã lưu cài đặt. Báo giá in sau này dùng thông tin mới.";
    });

    [RelayCommand]
    private Task ChonLogoAsync() => ChayAsync(async () =>
    {
        var file = filePicker.ChonFileMo("Ảnh|*.png;*.jpg;*.jpeg;*.bmp", "Chọn logo cửa hàng");
        if (file is null) return;
        Logo = await imageStorage.LuuAnhAsync(file);
        LogoHienThi = imageStorage.LayDuongDanDayDu(Logo);
    });

    [RelayCommand]
    private void XoaLogo()
    {
        Logo = null;
        LogoHienThi = null;
    }

    [RelayCommand]
    private Task MoHoSoNhuCauAsync() => navigation.NavigateToAsync<HoSoNhuCauViewModel>();
}
