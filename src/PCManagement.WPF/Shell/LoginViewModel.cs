using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Shell;

public partial class LoginViewModel(IAuthService auth, KetNoiDuLieu ketNoi) : BaseViewModel
{
    [ObservableProperty] private string _tenDangNhap = "";
    /// <summary>Vì sao phải đăng nhập lại, ví dụ tài khoản vừa bị khóa.</summary>
    [ObservableProperty] private string? _lyDoDangXuat;
    [ObservableProperty] private string? _thongBaoDaGui;

    public bool CoKetNoi => ketNoi.CoHoTro;
    public string MoTaKetNoi => ketNoi.MoTa;
    public string GoiYTaiKhoan => ketNoi.LaMayNhanVien
        ? "Dùng tài khoản được cấp cho bạn. Chưa có thì nhờ người dùng máy chủ thêm ở màn Tài khoản."
        : "Lần đầu dùng: tài khoản admin, mật khẩu admin123. Hãy đổi mật khẩu ngay sau khi đăng nhập.";

    [RelayCommand]
    private void MoKetNoi() => ketNoi.MoManHinh();

    public event Action? DangNhapThanhCong;
    /// <summary>Đăng nhập sai: View xóa ô mật khẩu để gõ lại từ đầu.</summary>
    public event Action? DangNhapThatBai;

    /// <param name="matKhau">Lấy từ PasswordBox (không binding được vì lý do bảo mật của WPF).</param>
    [RelayCommand]
    private Task DangNhapAsync(string? matKhau) => ChayAsync(async () =>
    {
        LyDoDangXuat = ThongBaoDaGui = null;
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

    [RelayCommand]
    private Task QuenMatKhauAsync() => ChayAsync(async () =>
    {
        LyDoDangXuat = ThongBaoDaGui = null;
        await auth.YeuCauCapLaiMatKhauAsync(TenDangNhap);
        ThongBaoDaGui = "Đã báo cho Quản lý. Có mật khẩu mới thì Quản lý đưa cho bạn. "
                        + "Riêng Chủ cửa hàng quên mật khẩu thì xem mục Tài khoản trong file HuongDanCaiDat.md.";
    });
}
