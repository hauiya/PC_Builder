using System.Collections.ObjectModel;
using System.Security.Cryptography;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.WPF.Common;

namespace PCManagement.WPF.Features.Settings.ViewModels;

/// <summary>Mật khẩu lấy từ các PasswordBox (WPF không cho binding mật khẩu).</summary>
public record DoiMatKhauThamSo(string Cu, string Moi, string NhapLai);
public record ThemNguoiDungThamSo(string MatKhau);

/// <summary>Đổi mật khẩu (mọi người) + quản lý tài khoản nhân viên (Chủ cửa hàng).</summary>
public partial class TaiKhoanViewModel(IAuthService auth, IPhienDangNhap phien, IDialogService dialog) : BaseViewModel, INavigationAware
{
    public ObservableCollection<NguoiDungDto> NguoiDungs { get; } = [];

    [ObservableProperty] private string? _thongBaoThanhCong;
    [ObservableProperty] private bool _dungMatKhauMacDinh;
    [ObservableProperty] private string _tenDangNhapMoi = "";
    [ObservableProperty] private string _hoTenMoi = "";
    [ObservableProperty] private bool _laChuCuaHangMoi;

    public bool LaChuCuaHang => phien.LaChuCuaHang;
    public string TenDangNhap => phien.TenDangNhap;
    public string HoTen => phien.HoTen;

    /// <summary>View xóa các ô mật khẩu sau khi đổi / thêm thành công.</summary>
    public event Action? CanXoaMatKhau;

    public Task OnNavigatedToAsync(object? thamSo) => ChayAsync(async () =>
    {
        ThongBaoThanhCong = null;
        OnPropertyChanged(nameof(LaChuCuaHang));
        OnPropertyChanged(nameof(TenDangNhap));
        OnPropertyChanged(nameof(HoTen));
        DungMatKhauMacDinh = await auth.DangDungMatKhauMacDinhAsync();
        await NapDanhSachAsync();
    });

    private async Task NapDanhSachAsync()
    {
        NguoiDungs.Clear();
        if (!phien.LaChuCuaHang) return;
        foreach (var n in await auth.LayDanhSachAsync()) NguoiDungs.Add(n);
    }

    [RelayCommand]
    private Task DoiMatKhauAsync(DoiMatKhauThamSo? ts) => ChayAsync(async () =>
    {
        if (ts is null) return;
        ThongBaoThanhCong = null;
        if (ts.Moi != ts.NhapLai) throw new ValidationException("Nhập lại mật khẩu mới chưa khớp.");
        await auth.DoiMatKhauAsync(ts.Cu, ts.Moi);
        DungMatKhauMacDinh = false;
        CanXoaMatKhau?.Invoke();
        ThongBaoThanhCong = "Đã đổi mật khẩu.";
    });

    [RelayCommand]
    private Task ThemNguoiDungAsync(ThemNguoiDungThamSo? ts) => ChayAsync(async () =>
    {
        if (ts is null) return;
        ThongBaoThanhCong = null;
        var ma = await auth.ThemNguoiDungAsync(TenDangNhapMoi, HoTenMoi, ts.MatKhau, LaChuCuaHangMoi);
        ThongBaoThanhCong = $"Đã thêm tài khoản {TenDangNhapMoi.Trim().ToLowerInvariant()} ({ma}).";
        TenDangNhapMoi = HoTenMoi = "";
        LaChuCuaHangMoi = false;
        CanXoaMatKhau?.Invoke();
        await NapDanhSachAsync();
    });

    [RelayCommand]
    private Task DoiTrangThaiAsync(NguoiDungDto? nd) => ChayAsync(async () =>
    {
        if (nd is null) return;
        ThongBaoThanhCong = null;
        await auth.DatTrangThaiAsync(nd.MaND, !nd.DangHoatDong);
        ThongBaoThanhCong = $"Đã {(nd.DangHoatDong ? "khóa" : "mở khóa")} tài khoản {nd.TenDangNhap}.";
        await NapDanhSachAsync();
    });

    [RelayCommand]
    private Task DatLaiMatKhauAsync(NguoiDungDto? nd) => ChayAsync(async () =>
    {
        if (nd is null) return;
        if (!dialog.XacNhan($"Đặt lại mật khẩu cho {nd.HoTen} ({nd.TenDangNhap})?", "Đặt lại mật khẩu")) return;
        // Mật khẩu tạm 8 ký tự, dễ đọc (bỏ 0/O, 1/l/I)
        const string kyTu = "abcdefghjkmnpqrstuvwxyz23456789";
        var tam = new string(Enumerable.Range(0, 8).Select(_ => kyTu[RandomNumberGenerator.GetInt32(kyTu.Length)]).ToArray());
        await auth.DatLaiMatKhauAsync(nd.MaND, tam);
        dialog.ThongBao($"Mật khẩu tạm của {nd.TenDangNhap}: {tam}\n\nĐưa cho nhân viên và nhắc đổi mật khẩu sau khi đăng nhập.",
            "Đặt lại mật khẩu");
    });
}
