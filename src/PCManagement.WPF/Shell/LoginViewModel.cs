using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Shell;

public partial class LoginViewModel(IAuthService auth, KetNoiDuLieu ketNoi) : BaseViewModel
{
    [ObservableProperty] private string _tenDangNhap = "";

    public bool CoKetNoi => ketNoi.CoHoTro;
    public string MoTaKetNoi => ketNoi.MoTa;

    [RelayCommand]
    private void MoKetNoi() => ketNoi.MoManHinh();

    public event Action? DangNhapThanhCong;
    /// <summary>Đăng nhập sai: View xóa ô mật khẩu để gõ lại từ đầu.</summary>
    public event Action? DangNhapThatBai;

    /// <param name="matKhau">Lấy từ PasswordBox (không binding được vì lý do bảo mật của WPF).</param>
    [RelayCommand]
    private Task DangNhapAsync(string? matKhau) => ChayAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(TenDangNhap) || string.IsNullOrEmpty(matKhau))
        {
            ThongBaoLoi = "Nhập tên đăng nhập và mật khẩu.";
            return;
        }
        if (await auth.DangNhapAsync(TenDangNhap, matKhau)) DangNhapThanhCong?.Invoke();
        else
        {
            ThongBaoLoi = "Sai tên đăng nhập hoặc mật khẩu, hoặc tài khoản đã bị khóa.";
            DangNhapThatBai?.Invoke();
        }
    });
}
