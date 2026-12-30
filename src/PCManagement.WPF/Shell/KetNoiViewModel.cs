using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Shell;

/// <summary>Màn "Kết nối dữ liệu": chọn máy này là máy chủ dùng một mình, máy chủ cho máy khác nối vào, hay máy nhân viên.</summary>
public partial class KetNoiViewModel : BaseViewModel
{
    /// <summary>Địa chỉ cố định của máy khi bật Mobile hotspot trên Windows.</summary>
    private const string IpDiemPhatSong = "192.168.137.1";
    private readonly KhoCauHinhKetNoi _kho;
    private readonly Action _goCaiDat;

    /// <param name="tenServerGoiY">Rỗng khi máy này không có SQL Server nào cho máy khác nối vào.</param>
    public KetNoiViewModel(KhoCauHinhKetNoi kho, string tenServerGoiY, string? loi, Action goCaiDat)
    {
        _kho = kho;
        _goCaiDat = goCaiDat;
        CoTheGoCaiDat = kho.Doc() is { DaChonVaiTro: false } or { Kieu: KieuKetNoi.MayNhanVien };
        var c = kho.Doc().DienTaiKhoanMacDinh();
        _kieu = c.Kieu;
        _tenServer = tenServerGoiY;
        HuongDanMayQuanLy = tenServerGoiY.Length > 0
            ? "Bản SQL Server nào từ 2016 trở lên cũng dùng được (Express, Developer…), trừ LocalDB. "
              + "Lần đầu cần bật TCP/IP và mở tường lửa, các bước nằm trong file HuongDanKetNoiWifi.md."
            : "Không tìm thấy SQL Server nào trên máy này cho máy khác nối vào (LocalDB không dùng được cho việc này). "
              + "Hãy cài một bản, ví dụ SQL Server Express (miễn phí), theo file HuongDanKetNoiWifi.md rồi mở lại màn này.";
        _diaChi = c.DiaChi;
        _cong = c.Cong.ToString(CultureInfo.InvariantCulture);
        _taiKhoan = c.TaiKhoan;
        MatKhauDaLuu = c.MatKhau;
        ThongBaoLoi = loi;
        var ip = KetNoiDuLieu.DiaChiMayNay();
        var chinh = ip.Where(x => x != IpDiemPhatSong).Take(1).ToList();
        DiaChiMayNay = ip.Count == 0 ? "Máy này chưa nối mạng."
            : chinh.Count == 0 ? $"Địa chỉ máy này để nhập ở máy nhân viên: {IpDiemPhatSong}"
            : $"Địa chỉ máy này để nhập ở máy nhân viên: {chinh[0]}"
              + (ip.Contains(IpDiemPhatSong) ? $"\nNếu máy nhân viên bắt Wi-Fi do chính máy này phát ra thì nhập {IpDiemPhatSong}." : "");
    }

    /// <summary>Máy nhân viên gỡ được ngay ở đây. Máy chủ phải đăng nhập rồi vào Cài đặt, vì gỡ là mất dữ liệu cửa hàng.</summary>
    public bool CoTheGoCaiDat { get; }

    [RelayCommand]
    private void GoCaiDat() => _goCaiDat();

    public string MatKhauDaLuu { get; }
    public string DiaChiMayNay { get; }
    public string HuongDanMayQuanLy { get; }

    /// <summary>Đã lưu xong → View đóng cửa sổ.</summary>
    public event Action? DaLuu;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LaMotMay), nameof(LaMayQuanLy), nameof(LaMayNhanVien))]
    private KieuKetNoi _kieu;

    [ObservableProperty] private string _tenServer;
    [ObservableProperty] private string _diaChi;
    [ObservableProperty] private string _cong;
    [ObservableProperty] private string _taiKhoan;
    [ObservableProperty] private string? _thongBaoThanhCong;

    public bool LaMotMay { get => Kieu == KieuKetNoi.MotMay; set { if (value) Kieu = KieuKetNoi.MotMay; } }
    public bool LaMayQuanLy { get => Kieu == KieuKetNoi.MayQuanLy; set { if (value) Kieu = KieuKetNoi.MayQuanLy; } }
    public bool LaMayNhanVien { get => Kieu == KieuKetNoi.MayNhanVien; set { if (value) Kieu = KieuKetNoi.MayNhanVien; } }

    partial void OnKieuChanged(KieuKetNoi value) => ThongBaoLoi = ThongBaoThanhCong = null;

    private CauHinhKetNoi ThuThap(string? matKhau)
    {
        if (!int.TryParse(Cong, NumberStyles.None, CultureInfo.InvariantCulture, out var cong))
            throw new ValidationException("Cổng phải là số (mặc định 1433).");
        var cu = _kho.Doc();
        // Chỉ nhớ tên server khi chọn máy chủ cho máy khác nối vào; ở kiểu khác ô đó mới là gợi ý, người dùng chưa chọn
        return cu with { Kieu = Kieu, DaChon = true, TenServer = LaMayQuanLy ? TenServer : cu.TenServer, DiaChi = DiaChi, Cong = cong, TaiKhoan = TaiKhoan, MatKhau = matKhau ?? "" };
    }

    private async Task<CauHinhKetNoi> ThuAsync(string? matKhau)
    {
        ThongBaoThanhCong = null;
        var c = ThuThap(matKhau);
        // Task.Run: phần dò tên máy của SqlClient có đoạn chạy đồng bộ, không để treo cửa sổ
        var kq = await Task.Run(() => ThuKetNoi.ThuAsync(c));
        if (!kq.ThanhCong) throw new BusinessException(kq.ThongBao);
        ThongBaoThanhCong = kq.ThongBao;
        return c;
    }

    /// <param name="matKhau">Lấy từ PasswordBox (WPF không cho binding mật khẩu).</param>
    [RelayCommand]
    private Task ThuKetNoiAsync(string? matKhau) => ChayAsync(() => ThuAsync(matKhau));

    [RelayCommand]
    private Task LuuAsync(string? matKhau) => ChayAsync(async () =>
    {
        _kho.Ghi(await ThuAsync(matKhau));   // chỉ lưu khi đã nối được
        DaLuu?.Invoke();
    });
}
