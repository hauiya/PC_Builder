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

/// <summary>Cài đặt: thông tin cửa hàng in trên báo giá, tham số đề xuất / báo giá, sao lưu & khôi phục.</summary>
public partial class CaiDatViewModel(
    ICaiDatService caiDatService,
    IBackupService backupService,
    IDuLieuCoSanService duLieuCoSan,
    IImageStorage imageStorage,
    IFilePickerService filePicker,
    IDialogService dialog,
    INavigationService navigation,
    IAuthService auth,
    KetNoiDuLieu ketNoi,
    CuaSoGoCaiDat goCaiDat) : BaseViewModel, INavigationAware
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
        SoLinhKienCoSan = (await duLieuCoSan.DemAsync()).SoLuong;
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
            TyLeCaoCap = DocSo(TyLeCaoCap, "Mức Nâng cấp"),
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

    // ================= Kết nối nhiều máy =================
    public bool CoKetNoi => ketNoi.CoHoTro;
    public string MoTaKetNoi => ketNoi.MoTa;

    [RelayCommand]
    private void MoKetNoi() => ketNoi.MoManHinh();

    [RelayCommand]
    private void GoCaiDat() => goCaiDat.Mo();

    // ================= Linh kiện có sẵn (bản 2.x tự nạp, hoặc nạp nhanh ở màn Danh mục) =================
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoLinhKienCoSan))]
    private int _soLinhKienCoSan;
    public bool CoLinhKienCoSan => SoLinhKienCoSan > 0;

    [RelayCommand]
    private Task XoaLinhKienCoSanAsync() => ChayAsync(async () =>
    {
        ThongBaoThanhCong = null;
        if (!dialog.XacNhan(
                $"Xóa {SoLinhKienCoSan} linh kiện có sẵn?\n\nLinh kiện bạn đã sửa hoặc đã đưa vào báo giá thì giữ lại.\n" +
                $"Dữ liệu hiện tại được tự sao lưu trước vào:\n{ThuMucTuDong}", "Xóa linh kiện có sẵn"))
            return;
        var kq = await Task.Run(() => duLieuCoSan.XoaAsync());
        SoLinhKienCoSan = 0;
        ThongBaoThanhCong = $"Đã xóa {kq.DaXoa} linh kiện có sẵn." + (kq.GiuLai > 0 ? $" Giữ lại {kq.GiuLai} linh kiện đã sửa hoặc đã có trong báo giá." : "");
    });

    // ================= Sao lưu & khôi phục =================
    [ObservableProperty] private string? _ketQuaSaoLuu;
    public string ThuMucTuDong => backupService.ThuMucTuDong;

    [RelayCommand]
    private Task SaoLuuAsync() => ChayAsync(async () =>
    {
        ThongBaoThanhCong = null;
        var thuMuc = filePicker.ChonThuMuc("Chọn thư mục lưu bản sao lưu (nên là ổ USB hoặc ổ khác)");
        if (thuMuc is null) return;
        var kq = await backupService.SaoLuuAsync(thuMuc);
        KetQuaSaoLuu = $"Đã sao lưu {kq.SoBanGhi:N0} bản ghi và {kq.SoAnh} ảnh ({kq.KichThuocByte / 1024.0:N0} KB):\n{kq.DuongDan}";
        if (dialog.XacNhan($"{KetQuaSaoLuu}\n\nMở thư mục chứa file?", "Sao lưu dữ liệu")) MoFile.Mo(thuMuc);
    });

    [RelayCommand]
    private Task KhoiPhucAsync() => ChayAsync(async () =>
    {
        ThongBaoThanhCong = null;
        await auth.YeuCauDuocKhoiPhucAsync();
        var file = filePicker.ChonFileMo("Bản sao lưu PC Advisor|PCManagement_SaoLuu_*.zip;*.zip", "Chọn file sao lưu để khôi phục");
        if (file is null) return;
        if (!dialog.XacNhan(
                $"Khôi phục từ:\n{System.IO.Path.GetFileName(file)}\n\nTOÀN BỘ dữ liệu hiện tại (linh kiện, báo giá, tài khoản…) sẽ bị thay bằng dữ liệu trong bản sao lưu.\n" +
                $"Dữ liệu hiện tại được tự sao lưu trước vào:\n{ThuMucTuDong}\n\nTiếp tục?", "Khôi phục dữ liệu"))
            return;
        var kq = await backupService.KhoiPhucAsync(file);
        dialog.ThongBao($"Đã khôi phục {kq.SoBanGhi:N0} bản ghi và {kq.SoAnh} ảnh.\nỨng dụng sẽ khởi động lại để nạp dữ liệu mới.", "Khôi phục dữ liệu");
        KhoiDongLai.ThucHien();
    });
}
