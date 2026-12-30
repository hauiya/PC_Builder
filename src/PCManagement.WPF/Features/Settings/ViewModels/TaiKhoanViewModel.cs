using System.Collections.ObjectModel;
using System.Security.Cryptography;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Enums;
using PCManagement.WPF.Common;

namespace PCManagement.WPF.Features.Settings.ViewModels;

/// <summary>Mật khẩu lấy từ các ô mật khẩu ở View (WPF không cho binding mật khẩu).</summary>
public record DoiMatKhauThamSo(string Cu, string Moi, string NhapLai);

public record LuaChonVaiTro(VaiTro GiaTri)
{
    public string Ten => GiaTri.Ten();
}

/// <summary>
/// Đổi mật khẩu (mọi người), thêm nhân viên và cấp lại mật khẩu cho họ (Quản lý), thêm / sửa / khóa mọi tài khoản (Chủ cửa hàng).
/// </summary>
public partial class TaiKhoanViewModel(IAuthService auth, IPhienDangNhap phien, IDialogService dialog) : BaseViewModel, INavigationAware
{
    public ObservableCollection<NguoiDungDto> NguoiDungs { get; } = [];
    /// <summary>Không có Chủ cửa hàng: quyền này chỉ một người, tạo ở phần riêng.</summary>
    public IReadOnlyList<LuaChonVaiTro> CacVaiTro { get; } = [new(VaiTro.NhanVien), new(VaiTro.QuanLy)];

    [ObservableProperty] private string? _thongBaoThanhCong;
    [ObservableProperty] private bool _dungMatKhauMacDinh;

    // Tạo Chủ cửa hàng (chỉ hiện khi cửa hàng chưa có)
    [ObservableProperty] private bool _canTaoChuCuaHang;
    [ObservableProperty] private string _tenDangNhapChu = "";
    [ObservableProperty] private string _hoTenChu = "";

    // Mật khẩu vừa cấp, hiện để sao chép đưa cho người dùng
    [ObservableProperty] private string? _nguoiVuaCap;
    [ObservableProperty] private string? _matKhauVuaCap;

    // Thêm hoặc sửa tài khoản
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DangThem), nameof(TieuDeForm), nameof(ChuNutLuu), nameof(DuocDoiVaiTro))]
    private NguoiDungDto? _nguoiDangSua;
    [ObservableProperty] private string _tenDangNhapMoi = "";
    [ObservableProperty] private string _hoTenMoi = "";
    [ObservableProperty] private VaiTro _vaiTroMoi = VaiTro.NhanVien;

    public bool LaChuCuaHang => phien.VaiTro == VaiTro.ChuCuaHang;
    public bool LaQuanLy => phien.VaiTro.TuQuanLyTroLen();
    public string TenDangNhap => phien.TenDangNhap;
    public string HoTen => $"{phien.HoTen} ({phien.VaiTro.Ten()})";
    public string GiaiThichQuyen => LaChuCuaHang
        ? "Khóa hoặc đổi vai trò thì người đang dùng tài khoản đó bị đăng xuất ngay."
        : "Bạn thêm được tài khoản Nhân viên và cấp lại mật khẩu cho họ. Thêm Quản lý, sửa hoặc khóa tài khoản do Chủ cửa hàng làm.";

    public bool DangThem => NguoiDangSua is null;
    /// <summary>Quản lý chỉ thêm được Nhân viên nên không có gì để chọn.</summary>
    public bool DuocDoiVaiTro => LaChuCuaHang && NguoiDangSua?.LaToi != true;
    public string TieuDeForm => NguoiDangSua is { } nd ? $"Sửa tài khoản {nd.TenDangNhap}" : LaChuCuaHang ? "Thêm tài khoản" : "Thêm tài khoản nhân viên";
    public string ChuNutLuu => DangThem ? "Thêm tài khoản" : "Lưu thay đổi";

    /// <summary>View xóa các ô mật khẩu sau khi đổi / thêm thành công.</summary>
    public event Action? CanXoaMatKhau;

    public Task OnNavigatedToAsync(object? thamSo) => ChayAsync(async () =>
    {
        ThongBaoThanhCong = MatKhauVuaCap = NguoiVuaCap = null;
        DungMatKhauMacDinh = await auth.DangDungMatKhauMacDinhAsync();
        CanTaoChuCuaHang = LaQuanLy && !await auth.CoChuCuaHangAsync();
        await NapDanhSachAsync();
    });

    private async Task NapDanhSachAsync()
    {
        NguoiDungs.Clear();
        if (!LaQuanLy) return;
        foreach (var n in await auth.LayDanhSachAsync()) NguoiDungs.Add(n);
    }

    /// <summary>Chạy một lệnh sửa dữ liệu rồi báo kết quả và nạp lại danh sách.</summary>
    private Task LamAsync(Func<Task<string>> lam) => ChayAsync(async () =>
    {
        ThongBaoThanhCong = MatKhauVuaCap = NguoiVuaCap = null;
        ThongBaoThanhCong = await lam();
        await NapDanhSachAsync();
    });

    [RelayCommand]
    private Task DoiMatKhauAsync(DoiMatKhauThamSo ts) => LamAsync(async () =>
    {
        if (ts.Moi != ts.NhapLai) throw new ValidationException("Nhập lại mật khẩu mới chưa khớp.");
        await auth.DoiMatKhauAsync(ts.Cu, ts.Moi);
        DungMatKhauMacDinh = false;
        CanXoaMatKhau?.Invoke();
        return "Đã đổi mật khẩu.";
    });

    [RelayCommand]
    private Task TaoChuCuaHangAsync(string matKhau) => LamAsync(async () =>
    {
        await auth.TaoChuCuaHangAsync(TenDangNhapChu, HoTenChu, matKhau);
        var ten = TenDangNhapChu.Trim().ToLowerInvariant();
        TenDangNhapChu = HoTenChu = "";
        CanTaoChuCuaHang = false;
        CanXoaMatKhau?.Invoke();
        return $"Đã tạo Chủ cửa hàng \"{ten}\". Khi cần thêm Quản lý, sửa hoặc khóa tài khoản, hãy đăng nhập bằng tài khoản này.";
    });

    [RelayCommand]
    private Task LuuTaiKhoanAsync(string matKhau) => LamAsync(async () =>
    {
        string kq;
        if (NguoiDangSua is { } nd)
        {
            await auth.SuaNguoiDungAsync(nd.MaND, HoTenMoi, VaiTroMoi);
            kq = $"Đã sửa tài khoản {nd.TenDangNhap}." + (nd.LaToi ? " Tên mới hiện sau khi đăng nhập lại." : "");
        }
        else
        {
            var ma = await auth.ThemNguoiDungAsync(TenDangNhapMoi, HoTenMoi, matKhau, VaiTroMoi);
            kq = $"Đã thêm tài khoản {TenDangNhapMoi.Trim().ToLowerInvariant()} ({ma}).";
        }
        BoSua();
        return kq;
    });

    [RelayCommand]
    private void Sua(NguoiDungDto nd)
    {
        NguoiDangSua = nd;
        (TenDangNhapMoi, HoTenMoi, VaiTroMoi) = (nd.TenDangNhap, nd.HoTen, nd.VaiTro);
    }

    [RelayCommand]
    private void BoSua()
    {
        NguoiDangSua = null;
        (TenDangNhapMoi, HoTenMoi, VaiTroMoi) = ("", "", VaiTro.NhanVien);
        CanXoaMatKhau?.Invoke();
    }

    [RelayCommand]
    private Task DoiTrangThaiAsync(NguoiDungDto nd)
    {
        if (nd.DangHoatDong && !dialog.XacNhan($"Khóa tài khoản {nd.TenDangNhap} ({nd.HoTen})?\n\nNếu đang dùng phần mềm, người này bị đăng xuất ngay và mất phần đang nhập dở.", "Khóa tài khoản"))
            return Task.CompletedTask;
        return LamAsync(async () =>
        {
            await auth.DatTrangThaiAsync(nd.MaND, !nd.DangHoatDong);
            return $"Đã {(nd.DangHoatDong ? "khóa" : "mở khóa")} tài khoản {nd.TenDangNhap}.";
        });
    }

    [RelayCommand]
    private Task CapMatKhauAsync(NguoiDungDto nd)
    {
        if (!dialog.XacNhan($"Cấp mật khẩu mới cho {nd.TenDangNhap} ({nd.HoTen})?\n\nMật khẩu cũ sẽ không dùng được nữa.", "Cấp lại mật khẩu"))
            return Task.CompletedTask;
        return LamAsync(async () =>
        {
            // 8 ký tự dễ đọc (bỏ 0/O, 1/l/I)
            var moi = RandomNumberGenerator.GetString("abcdefghjkmnpqrstuvwxyz23456789", 8);
            await auth.DatLaiMatKhauAsync(nd.MaND, moi);
            (NguoiVuaCap, MatKhauVuaCap) = (nd.TenDangNhap, moi);
            return $"Đã cấp mật khẩu mới cho {nd.TenDangNhap}. Sao chép bên dưới, đưa cho người này và nhắc đổi lại sau khi đăng nhập.";
        });
    }
}
