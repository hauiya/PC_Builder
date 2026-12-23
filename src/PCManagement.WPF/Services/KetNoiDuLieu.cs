using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.WPF.Common;
using PCManagement.WPF.Shell;

namespace PCManagement.WPF.Services;

/// <summary>Mở màn "Kết nối dữ liệu" và cho biết máy này đang dùng dữ liệu ở đâu.</summary>
public class KetNoiDuLieu(IServiceProvider services)
{
    private readonly KhoCauHinhKetNoi? _kho = services.GetService<KhoCauHinhKetNoi>();
    private CauHinhKetNoi? _dangDung;

    /// <summary>false ở bản chạy thử (dữ liệu XML, không có SQL Server).</summary>
    public bool CoHoTro => _kho is not null;

    /// <summary>Cấu hình lúc mở ứng dụng; đổi cấu hình thì ứng dụng khởi động lại.</summary>
    private CauHinhKetNoi DangDung => _dangDung ??= _kho?.Doc() ?? new CauHinhKetNoi();

    public string MoTa => DangDung.Kieu switch
    {
        KieuKetNoi.MayNhanVien => $"Dữ liệu: máy quản lý {DangDung.DiaChi}",
        KieuKetNoi.MayQuanLy => "Dữ liệu: máy này, máy khác cùng mạng nối vào được",
        _ => "Dữ liệu: chỉ trên máy này",
    };

    /// <summary>Hiện màn kết nối. Lưu xong thì khởi động lại ứng dụng để mọi màn dùng CSDL mới. Trả về true nếu đang khởi động lại.</summary>
    public bool MoManHinh(string? loi = null)
    {
        if (_kho is null) return false;
        var w = new KetNoiWindow(new KetNoiViewModel(_kho, TenServerGoiY(), loi));
        var chu = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive && x != w);
        if (chu is not null)
        {
            w.Owner = chu;
            w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        if (w.ShowDialog() != true) return false;
        KhoiDongLai.ThucHien();
        return true;
    }

    private string TenServerGoiY()
    {
        try
        {
            return services.GetRequiredService<TuDongKetNoi>().TenServerGoiY();
        }
        catch (Exception ex)
        {
            // Màn kết nối là chỗ để sửa khi kết nối hỏng nên phải luôn mở được: không dò được thì để trống cho người dùng tự nhập
            App.GhiLog(ex);
            return "";
        }
    }

    /// <summary>Các địa chỉ IPv4 trong mạng nội bộ của máy này; card có gateway (Wi-Fi/LAN đang dùng) đứng trước.</summary>
    public static IReadOnlyList<string> DiaChiMayNay()
        => NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .Select(n => n.GetIPProperties())
            .OrderByDescending(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
            .SelectMany(p => p.UnicastAddresses)
            .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && !a.Address.ToString().StartsWith("169.254.", StringComparison.Ordinal))
            .Select(a => a.Address.ToString())
            .Distinct()
            .ToList();
}
