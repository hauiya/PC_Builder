using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.WPF.Shell;

namespace PCManagement.WPF.Services;

/// <summary>
/// Hiện cửa sổ đăng nhập khi mở ứng dụng và khi đăng xuất, và theo dõi tài khoản đang dùng:
/// bị khóa hoặc bị đổi quyền (kể cả từ máy khác) thì đăng xuất ngay.
/// MainWindow (Singleton) được tạo một lần lúc khởi động rồi chỉ ẩn/hiện, không tạo mới.
/// </summary>
public class PhienLamViec
{
    /// <summary>Tài khoản bị khóa ở máy khác thì máy này đăng xuất sau tối đa chừng này.</summary>
    private static readonly TimeSpan ChuKyKiemTra = TimeSpan.FromSeconds(2);

    private readonly IServiceProvider _services;
    private readonly IPhienDangNhap _phien;
    private readonly DispatcherTimer _dongHo = new() { Interval = ChuKyKiemTra };
    private bool _dangHoi;

    public PhienLamViec(IServiceProvider services, IPhienDangNhap phien)
    {
        _services = services;
        _phien = phien;
        _dongHo.Tick += async (_, _) => await KiemTraTaiKhoanAsync();
    }

    /// <param name="thongBao">Lý do phải đăng nhập lại, hiện ở đầu cửa sổ.</param>
    /// <returns>true nếu đăng nhập thành công; false nếu người dùng bấm Thoát/đóng cửa sổ đăng nhập.</returns>
    public bool HienDangNhap(string? thongBao = null)
    {
        _dongHo.Stop();
        var w = _services.GetRequiredService<LoginWindow>();
        w.ThongBao = thongBao;
        if (w.ShowDialog() != true) return false;
        _dongHo.Start();
        return true;
    }

    /// <summary>
    /// Ẩn màn hình chính, hiện Đăng nhập dạng hộp thoại.
    /// Đúng → tải lại màn hình chính theo người dùng mới rồi hiện lại; Thoát → tắt ứng dụng.
    /// </summary>
    public async Task YeuCauDangNhapAsync(string? thongBao = null)
    {
        var main = _services.GetRequiredService<MainWindow>();
        main.Hide();
        if (!HienDangNhap(thongBao))
        {
            System.Windows.Application.Current.Shutdown();
            return;
        }
        await _services.GetRequiredService<MainViewModel>().KhoiDongAsync();
        main.Show();
        main.Activate();
    }

    public async Task DangXuatAsync()
    {
        if (!_services.GetRequiredService<IDialogService>().XacNhan("Đăng xuất khỏi phần mềm?"))
            return;
        if (!_phien.DaDangNhap) return;   // vừa bị đăng xuất trong lúc hộp hỏi còn mở
        _services.GetRequiredService<IAuthService>().DangXuat();
        await YeuCauDangNhapAsync(); // ẩn màn hình chính, hiện lại Đăng nhập
    }

    private async Task KiemTraTaiKhoanAsync()
    {
        if (_dangHoi || !_phien.DaDangNhap) return;
        _dangHoi = true;
        var maND = _phien.MaND;
        TinhTrangPhien tinhTrang;
        try
        {
            tinhTrang = await Task.Run(() => _services.GetRequiredService<IAuthService>().KiemTraPhienAsync());
        }
        catch (Exception)
        {
            return;   // mất kết nối tạm thời: giữ nguyên phiên, lần sau hỏi lại
        }
        finally
        {
            _dangHoi = false;
        }
        if (_phien.MaND != maND) return;   // đã đăng xuất hoặc đổi người trong lúc chờ CSDL trả lời

        _services.GetRequiredService<MainViewModel>().SoYeuCauMatKhau = tinhTrang.SoYeuCauMatKhau;
        if (tinhTrang.LyDoDangXuat is { } lyDo) await BuocDangXuatAsync(lyDo);
    }

    /// <summary>Đăng xuất không hỏi, kể cả khi đang mở hộp thoại hay đang nhập dở.</summary>
    private async Task BuocDangXuatAsync(string lyDo)
    {
        _dongHo.Stop();
        _services.GetRequiredService<IAuthService>().DangXuat();
        var main = _services.GetRequiredService<MainWindow>();
        main.Hide();
        foreach (var w in System.Windows.Application.Current.Windows.OfType<Window>().Where(w => w != main).ToList()) w.Close();
        HopThoaiWindows.DongTatCa();
        // Chờ hộp thoại đóng hẳn và lệnh đang chạy dở dừng lại, rồi mới hiện màn đăng nhập
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        await YeuCauDangNhapAsync(lyDo);
    }
}
