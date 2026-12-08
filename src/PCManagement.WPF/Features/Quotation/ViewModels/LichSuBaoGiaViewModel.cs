using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Quotation.Abstractions;
using PCManagement.Application.Quotation.Dtos;
using PCManagement.Domain.Enums;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Quotation.ViewModels;

public record LocTrangThai(string Ten, TrangThaiBaoGia? GiaTri);

/// <summary>Lịch sử báo giá: tìm theo khách / số báo giá / SĐT / ngày, mở, nhân bản, xuất file.</summary>
public partial class LichSuBaoGiaViewModel(
    IBaoGiaService baoGiaService,
    IFilePickerService filePicker,
    IDialogService dialog,
    INavigationService navigation) : BaseViewModel, INavigationAware
{
    private CancellationTokenSource? _ctsGo;
    private IReadOnlyList<BaoGiaDto> _tatCa = [];

    public ObservableCollection<BaoGiaDong> BaoGias { get; } = [];
    public IReadOnlyList<LocTrangThai> CacTrangThai { get; } =
    [
        new("Mọi trạng thái", null), new("Nháp", TrangThaiBaoGia.Nhap), new("Đã gửi khách", TrangThaiBaoGia.DaGui),
        new("Khách đã chốt", TrangThaiBaoGia.DaChot), new("Đã hủy", TrangThaiBaoGia.Huy),
    ];

    [ObservableProperty] private string _tuKhoa = "";
    [ObservableProperty] private string _soDienThoai = "";
    [ObservableProperty] private DateTime? _ngay;
    [ObservableProperty] private LocTrangThai? _trangThai;
    [ObservableProperty] private string _thongKe = "";

    public Task OnNavigatedToAsync(object? thamSo)
    {
        TrangThai ??= CacTrangThai[0];
        return TaiLaiAsync();
    }

    partial void OnTuKhoaChanged(string value) => _ = TaiLaiSauKhiGoAsync();
    partial void OnSoDienThoaiChanged(string value) => _ = TaiLaiSauKhiGoAsync();
    partial void OnNgayChanged(DateTime? value) => _ = TaiLaiAsync();
    partial void OnTrangThaiChanged(LocTrangThai? value) => LocVaHienThi();

    private async Task TaiLaiSauKhiGoAsync()
    {
        _ctsGo?.Cancel();
        var cts = _ctsGo = new CancellationTokenSource();
        try
        {
            await Task.Delay(300, cts.Token);
            await TaiLaiAsync();
        }
        catch (TaskCanceledException)
        {
            // gõ tiếp
        }
    }

    [RelayCommand]
    private Task TaiLaiAsync() => ChayAsync(async () =>
    {
        _tatCa = await baoGiaService.TimKiemAsync(TuKhoa, SoDienThoai, Ngay);
        LocVaHienThi();
    });

    private void LocVaHienThi()
    {
        var ds = _tatCa.Where(b => TrangThai?.GiaTri is not { } tt || b.TrangThai == tt).ToList();
        BaoGias.Clear();
        foreach (var b in ds) BaoGias.Add(new BaoGiaDong(b));
        ThongKe = $"{ds.Count} báo giá · tổng {NhapLieu.DinhDangTien(ds.Sum(b => b.TongTien))} ₫";
    }

    [RelayCommand]
    private void XoaLoc()
    {
        TuKhoa = SoDienThoai = "";
        Ngay = null;
        TrangThai = CacTrangThai[0];
    }

    [RelayCommand]
    private Task TaoMoiAsync() => navigation.NavigateToAsync<BaoGiaEditViewModel>();

    [RelayCommand]
    private Task MoAsync(BaoGiaDong? b) => b is null ? Task.CompletedTask : navigation.NavigateToAsync<BaoGiaEditViewModel>(b.MaBG);

    [RelayCommand]
    private Task NhanBanAsync(BaoGiaDong? b) => ChayAsync(async () =>
    {
        if (b is null) return;
        await navigation.NavigateToAsync<BaoGiaEditViewModel>(await baoGiaService.NhanBanAsync(b.MaBG));
    });

    [RelayCommand]
    private Task XuatPdfAsync(BaoGiaDong? b) => XuatAsync(b, ".pdf", "PDF|*.pdf", baoGiaService.XuatPdfAsync);

    [RelayCommand]
    private Task XuatExcelAsync(BaoGiaDong? b) => XuatAsync(b, ".xlsx", "Excel|*.xlsx", baoGiaService.XuatExcelAsync);

    private Task XuatAsync(BaoGiaDong? b, string duoi, string boLoc, Func<string, string, CancellationToken, Task> xuat) => ChayAsync(async () =>
    {
        if (b is null) return;
        var ten = string.Concat($"{b.SoBaoGia}_{b.TenKhachHang}".Split(System.IO.Path.GetInvalidFileNameChars())) + duoi;
        var file = filePicker.ChonFileLuu(boLoc, ten, "Lưu báo giá");
        if (file is null) return;
        await xuat(b.MaBG, file, default);
        if (dialog.XacNhan($"Đã lưu file:\n{file}\n\nMở file ngay?", "Xuất báo giá")) MoFile.Mo(file);
    });
}

/// <summary>Một dòng trong bảng lịch sử báo giá.</summary>
public class BaoGiaDong(BaoGiaDto b)
{
    public string MaBG => b.MaBG;
    public string SoBaoGia => b.SoBaoGia;
    public DateTime NgayBaoGia => b.NgayBaoGia;
    public DateTime HieuLucDen => b.HieuLucDen;
    public string TenKhachHang => b.TenKhachHang;
    public string? SoDienThoai => b.SoDienThoai;
    public string PhuongAn => TrangThaiBaoGiaText.Ten(b.MucCauHinh);
    public int SoDong => b.Dong.Count;
    public decimal TongTien => b.TongTien;
    public TrangThaiBaoGia TrangThai => b.TrangThai;
    public string TenTrangThai => TrangThaiBaoGiaText.Ten(b.TrangThai);
    public bool HetHieuLuc => b.HetHieuLuc && b.TrangThai is TrangThaiBaoGia.Nhap or TrangThaiBaoGia.DaGui;
}
