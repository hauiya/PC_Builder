using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Shell;

/// <summary>Cho xem trước những gì sẽ mất rồi mới gỡ. Trên máy chủ phải gõ XOA để xác nhận vì dữ liệu cửa hàng mất theo.</summary>
public partial class GoCaiDatViewModel(IGoCaiDatService goCaiDat, IAuthService auth, IFilePickerService filePicker, IDialogService dialog) : BaseViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DaXemTruoc), nameof(CoCSDL), nameof(MoTaPhanMem), nameof(MoTaRieng), nameof(MoTaCSDL))]
    private PhamViGoCaiDat? _phamVi;
    [ObservableProperty] private bool _saoLuuTruoc = true;
    [ObservableProperty] private string _xacNhan = "";

    public bool DaXemTruoc => PhamVi is not null;
    public bool CoCSDL => PhamVi?.TenCSDL is not null;
    public string MoTaPhanMem => PhamVi is not { } p ? ""
        : p.BietFilePhanMem ? $"• Phần mềm trong {p.ThuMucPhanMem}"
        : $"• (Thư mục {p.ThuMucPhanMem} được giữ lại vì đang chạy từ mã nguồn, không phải từ gói cài đặt)";
    public string MoTaRieng => $"• Kết nối đã lưu, ảnh, nhật ký và các bản tự sao lưu trong {PhamVi?.ThuMucRieng}";
    public string MoTaCSDL => PhamVi is not { TenCSDL: { } ten } p ? ""
        : $"• Cơ sở dữ liệu {ten}: {p.SoLinhKien:N0} linh kiện, {p.SoBaoGia:N0} báo giá, {p.SoKhachHang:N0} khách hàng và mọi tài khoản. Các máy nhân viên cũng không dùng được nữa";

    public Task MoAsync() => ChayAsync(async () =>
    {
        var phamVi = await goCaiDat.XemTruocAsync();
        if (phamVi.TenCSDL is not null) await auth.YeuCauDuocXoaCuaHangAsync();
        PhamVi = phamVi;
    });

    [RelayCommand]
    private Task GoAsync() => ChayAsync(async () =>
    {
        string? noiCat = null;
        if (CoCSDL)
        {
            if (XacNhan.Trim().ToUpperInvariant() is not ("XOA" or "XÓA")) throw new ValidationException("Gõ XOA vào ô xác nhận rồi bấm lại.");
            if (SaoLuuTruoc && (noiCat = filePicker.ChonThuMuc("Chọn nơi cất bản sao lưu (nên là ổ USB)")) is null) return;
        }
        else if (!dialog.XacNhan("Gỡ PC Advisor khỏi máy này?\n\nDữ liệu trên máy chủ không bị ảnh hưởng.", "Gỡ cài đặt")) return;

        var kq = await Task.Run(() => goCaiDat.XoaDuLieuAsync(noiCat));
        var conSot = kq.ChuaXoaDuoc.ToList();
        auth.DangXuat();   // CSDL không còn, dừng việc hỏi lại tài khoản mỗi vài giây
        if (Environment.ProcessPath is { } exe) DauVetWindows.XoaLoiTat(exe);
        if (await Task.Run(DauVetWindows.CoLuatTuongLua) && !await DauVetWindows.XoaLuatTuongLuaAsync())
            conSot.Add("luật tường lửa \"PCManagement SQL 1433\" (Windows Defender Firewall → Inbound Rules)");
        conSot.AddRange(goCaiDat.XoaPhanMem());

        dialog.ThongBao("Đã gỡ PC Advisor. Phần mềm sẽ đóng và tự xóa nốt trong vài giây."
            + (kq.FileSaoLuu is null ? "" : $"\n\nBản sao lưu: {kq.FileSaoLuu}")
            + (conSot.Count == 0 ? "" : "\n\nChưa xóa được, bạn tự xóa giúp:\n• " + string.Join("\n• ", conSot)), "Gỡ cài đặt");
        goCaiDat.DonNotSauKhiDong();
        System.Windows.Application.Current.Shutdown();
    });
}
