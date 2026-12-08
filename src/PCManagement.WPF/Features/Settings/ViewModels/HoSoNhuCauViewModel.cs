using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Recommendation.Abstractions;
using PCManagement.Application.Recommendation.Messages;
using PCManagement.Domain.Entities.Recommendation;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Settings.ViewModels;

/// <summary>Cài đặt → hồ sơ nhu cầu và phần mềm. Thêm nhu cầu mới không cần sửa code.</summary>
public partial class HoSoNhuCauViewModel(
    IHoSoNhuCauService hoSoService,
    IDanhMucService danhMucService,
    INavigationService navigation) : BaseViewModel, INavigationAware
{
    private Dictionary<string, string> _tenNhom = new();

    public ObservableCollection<HoSoNhuCau> HoSos { get; } = [];
    public ObservableCollection<PhanBoDongViewModel> PhanBos { get; } = [];
    public ObservableCollection<PhanMemViewModel> PhanMems { get; } = [];

    [ObservableProperty] private HoSoNhuCau? _hoSoDangChon;
    [ObservableProperty] private string? _thongBaoThanhCong;

    // Form hồ sơ
    [ObservableProperty] private string _maHoSo = "";
    [ObservableProperty] private string _tenHoSo = "";
    [ObservableProperty] private string? _moTa;
    [ObservableProperty] private bool _canVGARoi;
    [ObservableProperty] private bool _dangDung = true;
    [ObservableProperty] private string _ramToiThieu = "8";
    [ObservableProperty] private string _ssdToiThieu = "256";
    [ObservableProperty] private string _diemCPUToiThieu = "0";
    [ObservableProperty] private string _diemVGAToiThieu = "0";
    [ObservableProperty] private decimal _tongTyLe;

    public bool TongHopLe => TongTyLe == 100m;
    public string TieuDeForm => string.IsNullOrEmpty(MaHoSo) ? "Hồ sơ mới" : $"Sửa hồ sơ {MaHoSo}";

    partial void OnTongTyLeChanged(decimal value) => OnPropertyChanged(nameof(TongHopLe));
    partial void OnMaHoSoChanged(string value) => OnPropertyChanged(nameof(TieuDeForm));

    public Task OnNavigatedToAsync(object? thamSo) => ChayAsync(async () =>
    {
        _tenNhom = (await danhMucService.LayNhomAsync()).Where(n => n.CoKiemTraTuongThich).ToDictionary(n => n.MaNhom, n => n.TenNhom);
        await NapHoSoAsync(HoSoDangChon?.MaHoSo);
        await NapPhanMemAsync();
    });

    private async Task NapHoSoAsync(string? chon)
    {
        HoSos.Clear();
        foreach (var h in await hoSoService.LayTatCaAsync(chiDangDung: false)) HoSos.Add(h);
        HoSoDangChon = HoSos.FirstOrDefault(h => h.MaHoSo == chon) ?? HoSos.FirstOrDefault();
        if (HoSoDangChon is null) ThemHoSo();
    }

    partial void OnHoSoDangChonChanged(HoSoNhuCau? value)
    {
        if (value is null) return;
        ThongBaoThanhCong = null;
        ThongBaoLoi = null;
        DoVaoForm(value);
    }

    private void DoVaoForm(HoSoNhuCau h)
    {
        MaHoSo = h.MaHoSo;
        TenHoSo = h.TenHoSo;
        MoTa = h.MoTa;
        CanVGARoi = h.CanVGARoi;
        DangDung = h.DangDung;
        RamToiThieu = h.RAMToiThieuGB.ToString(CultureInfo.InvariantCulture);
        SsdToiThieu = h.SSDToiThieuGB.ToString(CultureInfo.InvariantCulture);
        DiemCPUToiThieu = h.DiemCPUToiThieu.ToString(CultureInfo.InvariantCulture);
        DiemVGAToiThieu = h.DiemVGAToiThieu.ToString(CultureInfo.InvariantCulture);

        PhanBos.Clear();
        foreach (var (ma, ten) in _tenNhom)
        {
            var pb = h.PhanBoNganSachs.FirstOrDefault(p => p.MaNhom == ma);
            PhanBos.Add(new PhanBoDongViewModel(ma, ten, pb?.TyLe ?? 0, pb?.MucDoUuTien ?? 0, TinhTong));
        }
        TinhTong();
    }

    private void TinhTong() => TongTyLe = PhanBos.Sum(p => p.GiaTriTyLe ?? 0);

    [RelayCommand]
    private void ThemHoSo()
    {
        HoSoDangChon = null;
        DoVaoForm(new HoSoNhuCau { RAMToiThieuGB = 16, SSDToiThieuGB = 500 });
        ThongBaoThanhCong = null;
    }

    [RelayCommand]
    private Task LuuHoSoAsync() => ChayAsync(async () =>
    {
        ThongBaoThanhCong = null;
        var loiTyLe = PhanBos.FirstOrDefault(p => p.GiaTriTyLe is null);
        if (loiTyLe is not null) throw new ValidationException($"Tỷ lệ của nhóm {loiTyLe.TenNhom} không hợp lệ.");

        var hs = new HoSoNhuCau
        {
            MaHoSo = MaHoSo,
            TenHoSo = TenHoSo,
            MoTa = string.IsNullOrWhiteSpace(MoTa) ? null : MoTa.Trim(),
            CanVGARoi = CanVGARoi,
            DangDung = DangDung,
            RAMToiThieuGB = NhapLieu.DocSoNguyen(RamToiThieu, "RAM tối thiểu"),
            SSDToiThieuGB = NhapLieu.DocSoNguyen(SsdToiThieu, "SSD tối thiểu"),
            DiemCPUToiThieu = NhapLieu.DocSoNguyen(DiemCPUToiThieu, "Điểm CPU tối thiểu"),
            DiemVGAToiThieu = NhapLieu.DocSoNguyen(DiemVGAToiThieu, "Điểm VGA tối thiểu"),
            PhanBoNganSachs = PhanBos.Select(p => new PhanBoNganSach
            {
                MaNhom = p.MaNhom, TyLe = p.GiaTriTyLe!.Value, MucDoUuTien = NhapLieu.DocSoNguyen(p.UuTien, $"Ưu tiên nhóm {p.TenNhom}"),
            }).ToList(),
        };

        var ma = await hoSoService.LuuAsync(hs);
        await NapHoSoAsync(ma);
        ThongBaoThanhCong = $"Đã lưu hồ sơ \"{hs.TenHoSo.Trim()}\". Màn Tư vấn dùng được ngay.";
        WeakReferenceMessenger.Default.Send(new HoSoNhuCauDaThayDoiMessage());
    });

    // ================= Phần mềm =================
    private async Task NapPhanMemAsync()
    {
        PhanMems.Clear();
        foreach (var p in await hoSoService.LayPhanMemAsync()) PhanMems.Add(PhanMemViewModel.Tu(p));
    }

    [RelayCommand]
    private void ThemPhanMem() => PhanMems.Add(new PhanMemViewModel());

    [RelayCommand]
    private Task LuuPhanMemAsync(PhanMemViewModel? pm) => ChayAsync(async () =>
    {
        if (pm is null) return;
        ThongBaoThanhCong = null;
        pm.Ma = await hoSoService.LuuPhanMemAsync(pm.SangEntity());
        ThongBaoThanhCong = $"Đã lưu phần mềm \"{pm.Ten.Trim()}\".";
        WeakReferenceMessenger.Default.Send(new HoSoNhuCauDaThayDoiMessage());
    });

    [RelayCommand]
    private Task QuayLaiAsync() => navigation.NavigateToAsync<CaiDatViewModel>();
}

/// <summary>Một nhóm linh kiện trong bảng phân bổ ngân sách.</summary>
public partial class PhanBoDongViewModel(string maNhom, string tenNhom, decimal tyLe, int uuTien, Action khiDoi) : ObservableObject
{
    public string MaNhom { get; } = maNhom;
    public string TenNhom { get; } = tenNhom;

    [ObservableProperty] private string _tyLe = tyLe.ToString("0.##", CultureInfo.InvariantCulture);
    [ObservableProperty] private string _uuTien = uuTien.ToString(CultureInfo.InvariantCulture);

    public decimal? GiaTriTyLe => string.IsNullOrWhiteSpace(TyLe) ? 0
        : decimal.TryParse(TyLe.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : null;

    partial void OnTyLeChanged(string value) => khiDoi();
}

/// <summary>Một dòng phần mềm (sửa trực tiếp trên bảng).</summary>
public partial class PhanMemViewModel : ObservableObject
{
    [ObservableProperty] private string _ma = "";
    [ObservableProperty] private string _ten = "";
    [ObservableProperty] private bool _canVGARoi;
    [ObservableProperty] private string _ram = "8";
    [ObservableProperty] private string _diemCPU = "0";
    [ObservableProperty] private string _diemVGA = "0";
    [ObservableProperty] private string _vram = "0";

    public static PhanMemViewModel Tu(PhanMem p) => new()
    {
        Ma = p.MaPM, Ten = p.TenPM, CanVGARoi = p.CanVGARoi, Ram = p.RAMToiThieuGB.ToString(CultureInfo.InvariantCulture),
        DiemCPU = p.DiemCPUToiThieu.ToString(CultureInfo.InvariantCulture), DiemVGA = p.DiemVGAToiThieu.ToString(CultureInfo.InvariantCulture),
        Vram = p.VRAMToiThieuGB.ToString(CultureInfo.InvariantCulture),
    };

    public PhanMem SangEntity() => new()
    {
        MaPM = Ma, TenPM = Ten, CanVGARoi = CanVGARoi,
        RAMToiThieuGB = NhapLieu.DocSoNguyen(Ram, "RAM tối thiểu"),
        DiemCPUToiThieu = NhapLieu.DocSoNguyen(DiemCPU, "Điểm CPU"),
        DiemVGAToiThieu = NhapLieu.DocSoNguyen(DiemVGA, "Điểm VGA"),
        VRAMToiThieuGB = NhapLieu.DocSoNguyen(Vram, "VRAM"),
    };
}
