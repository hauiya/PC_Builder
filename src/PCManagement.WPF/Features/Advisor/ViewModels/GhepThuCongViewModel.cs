using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Quotation.Abstractions;
using PCManagement.Application.Recommendation.Abstractions;
using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Recommendation;
using PCManagement.Domain.Enums;
using PCManagement.WPF.Common;
using PCManagement.WPF.Features.Quotation.ViewModels;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Advisor.ViewModels;

/// <summary>
/// Màn ghép cấu hình thủ công (CMP): chọn từng linh kiện, kiểm tra tương thích chạy lại ngay
/// mỗi khi đổi linh kiện, mỗi dòng có biểu tượng xanh/vàng/đỏ, di chuột xem lý do.
/// </summary>
public partial class GhepThuCongViewModel(
    ILinhKienService linhKienService,
    ICompatibilityEngine engine,
    IBoiCanhKiemTraProvider boiCanhProvider,
    IHoSoNhuCauService hoSoService,
    IBaoGiaService baoGiaService,
    INavigationService navigation) : BaseViewModel, INavigationAware
{
    private static readonly (string Ma, string Ten, bool BatBuoc, bool ChoNhieu)[] CacNhom =
    [
        (MaNhomLinhKien.CPU, "CPU", true, false),
        (MaNhomLinhKien.Mainboard, "Mainboard", true, false),
        (MaNhomLinhKien.RAM, "RAM", true, true),
        (MaNhomLinhKien.VGA, "Card đồ họa", false, false),
        (MaNhomLinhKien.OCung, "Ổ cứng / SSD", true, true),
        (MaNhomLinhKien.PSU, "Nguồn", true, false),
        (MaNhomLinhKien.Case, "Case", true, false),
        (MaNhomLinhKien.TanNhiet, "Tản nhiệt", false, false),
    ];

    private BoiCanhKiemTra _boiCanh = new();
    private CauHinh _cauHinh = new();
    private bool _daNap;

    public ObservableCollection<ONhomViewModel> ONhoms { get; } = [];
    public ObservableCollection<KetQuaKiemTra> KetQuas { get; } = [];
    public ObservableCollection<HoSoNhuCau> HoSos { get; } = [];

    [ObservableProperty] private HoSoNhuCau? _hoSoDangChon;
    [ObservableProperty] private decimal _tongTien;
    [ObservableProperty] private MucDoLoi? _trangThai;
    [ObservableProperty] private string _tenTrangThai = "Chưa chọn linh kiện";
    [ObservableProperty] private string? _conThieu;

    public async Task OnNavigatedToAsync(object? thamSo)
    {
        await NapAsync();
        // Mở từ màn Tư vấn: đổ sẵn cấu hình của cột được chọn
        if (thamSo is CauHinh ch && _daNap) NapCauHinh(ch);
    }

    private void NapCauHinh(CauHinh ch)
    {
        foreach (var o in ONhoms) o.BoChonKhongKiemTra();
        void Dat(string ma, LinhKien? lk, int soLuong = 1)
        {
            if (lk is null) return;
            var o = ONhoms.First(x => x.MaNhom == ma);
            o.DatKhongKiemTra(o.UngViens.FirstOrDefault(u => u.MaLK == lk.MaLK) ?? lk, soLuong);
        }
        Dat(MaNhomLinhKien.CPU, ch.CPU);
        Dat(MaNhomLinhKien.Mainboard, ch.Mainboard);
        Dat(MaNhomLinhKien.RAM, ch.RAMs.FirstOrDefault(), ch.RAMs.Count);
        Dat(MaNhomLinhKien.VGA, ch.VGA);
        Dat(MaNhomLinhKien.OCung, ch.OCungs.FirstOrDefault(), ch.OCungs.Count);
        Dat(MaNhomLinhKien.PSU, ch.PSU);
        Dat(MaNhomLinhKien.Case, ch.Case);
        Dat(MaNhomLinhKien.TanNhiet, ch.TanNhiet);
        KiemTraLai();
    }

    /// <summary>
    /// Nạp lại mỗi lần mở màn, vì linh kiện có thể vừa được thêm, sửa giá hay hết hàng. Cấu hình đang ghép dở được giữ nguyên.
    /// </summary>
    private async Task NapAsync()
    {
        await ChayAsync(async () =>
        {
            var dangGhep = _cauHinh;
            var maHoSo = HoSoDangChon?.MaHoSo;
            _daNap = false;   // chưa kiểm tra lại khi các danh sách còn nạp dở
            HoSos.Clear();
            HoSos.Add(new HoSoNhuCau { MaHoSo = "", TenHoSo = "(không chọn)" });
            foreach (var h in await hoSoService.LayTatCaAsync()) HoSos.Add(h);
            HoSoDangChon = HoSos.FirstOrDefault(h => h.MaHoSo == maHoSo) ?? HoSos[0];

            ONhoms.Clear();
            foreach (var (ma, ten, batBuoc, choNhieu) in CacNhom)
            {
                var ungVien = await linhKienService.LayUngVienAsync(ma, decimal.MaxValue);
                ONhoms.Add(new ONhomViewModel(ma, ten, batBuoc, choNhieu, ungVien, KiemTraLai));
            }
            _boiCanh = await boiCanhProvider.LayAsync(string.IsNullOrEmpty(HoSoDangChon.MaHoSo) ? null : HoSoDangChon.MaHoSo);
            _daNap = true;
            NapCauHinh(dangGhep);
        });
    }

    partial void OnHoSoDangChonChanged(HoSoNhuCau? value) => _ = !_daNap ? Task.CompletedTask : ChayAsync(async () =>
    {
        _boiCanh = await boiCanhProvider.LayAsync(string.IsNullOrEmpty(value?.MaHoSo) ? null : value.MaHoSo);
        KiemTraLai();
    });

    /// <summary>Dựng CauHinh từ các ô đang chọn rồi chạy cả 9 quy tắc (nhanh, chạy đồng bộ mỗi lần đổi).</summary>
    private void KiemTraLai()
    {
        if (!_daNap) return;
        T? Chon<T>(string ma) where T : LinhKien => ONhoms.First(o => o.MaNhom == ma).DaChon as T;
        List<T> ChonNhieu<T>(string ma) where T : LinhKien
        {
            var o = ONhoms.First(x => x.MaNhom == ma);
            return o.DaChon is T lk ? Enumerable.Repeat(lk, Math.Max(1, o.SoLuong)).ToList() : [];
        }

        var ch = new CauHinh
        {
            CPU = Chon<CPU>(MaNhomLinhKien.CPU),
            Mainboard = Chon<Mainboard>(MaNhomLinhKien.Mainboard),
            RAMs = ChonNhieu<RAM>(MaNhomLinhKien.RAM),
            VGA = Chon<VGA>(MaNhomLinhKien.VGA),
            OCungs = ChonNhieu<OCung>(MaNhomLinhKien.OCung),
            PSU = Chon<PSU>(MaNhomLinhKien.PSU),
            Case = Chon<CaseMayTinh>(MaNhomLinhKien.Case),
            TanNhiet = Chon<TanNhiet>(MaNhomLinhKien.TanNhiet),
        };

        _cauHinh = ch;
        var kq = engine.KiemTra(ch, _boiCanh);
        KetQuas.Clear();
        foreach (var k in kq) KetQuas.Add(k);

        foreach (var o in ONhoms)
        {
            var lienQuan = kq.Where(k => k.LienQuan(o.MaNhom)).ToList();
            o.MucDo = o.DaChon is null && lienQuan.Count == 0 ? null : lienQuan.Count == 0 ? MucDoLoi.Hop : lienQuan.Max(k => k.MucDo);
            o.LyDo = lienQuan.Count == 0 ? (o.DaChon is null ? null : "Tương thích") : string.Join("\n", lienQuan.Select(k => $"[{k.MaQuyTac}] {k.LyDo}"));
        }

        TongTien = ONhoms.Sum(o => o.ThanhTien);
        var thieu = ONhoms.Where(o => o.BatBuoc && o.DaChon is null).Select(o => o.TenNhom).ToList();
        ConThieu = thieu.Count == 0 ? null : "Còn thiếu: " + string.Join(", ", thieu);

        var coChon = ONhoms.Any(o => o.DaChon is not null);
        TrangThai = coChon ? engine.TrangThaiTongHop(kq) : null;
        TenTrangThai = !coChon ? "Chưa chọn linh kiện"
            : TrangThai switch
            {
                MucDoLoi.Loi => $"Có {kq.Count(k => k.LaLoi())} lỗi không tương thích",
                MucDoLoi.CanhBao => $"Tương thích, có {kq.Count} cảnh báo",
                _ => "Các linh kiện tương thích",
            };
    }

    [RelayCommand]
    private void LamLai()
    {
        foreach (var o in ONhoms) o.BoChonKhongKiemTra();
        KiemTraLai();
    }

    [RelayCommand]
    private Task TaoBaoGiaAsync() => ChayAsync(async () =>
    {
        _cauHinh.Muc = MucCauHinh.ThuCong;
        var bg = await baoGiaService.TaoTuCauHinhAsync(_cauHinh,
            string.IsNullOrEmpty(HoSoDangChon?.MaHoSo) ? null : HoSoDangChon.MaHoSo, MucCauHinh.ThuCong);
        await navigation.NavigateToAsync<BaoGiaEditViewModel>(bg);
    });

    [RelayCommand]
    private Task QuayLaiAsync() => navigation.NavigateToAsync<TuVanCauHinhViewModel>();
}

/// <summary>Một dòng (một nhóm linh kiện) trên màn ghép thủ công.</summary>
public partial class ONhomViewModel : ObservableObject
{
    private readonly Action _khiDoi;
    private bool _imLang;

    public ONhomViewModel(string maNhom, string tenNhom, bool batBuoc, bool choNhieu, IEnumerable<LinhKien> ungVien, Action khiDoi)
    {
        MaNhom = maNhom;
        TenNhom = tenNhom;
        BatBuoc = batBuoc;
        ChoNhieu = choNhieu;
        _khiDoi = khiDoi;
        foreach (var lk in ungVien) UngViens.Add(lk);
    }

    public string MaNhom { get; }
    public string TenNhom { get; }
    public bool BatBuoc { get; }
    public bool ChoNhieu { get; }
    public string NhanHienThi => BatBuoc ? TenNhom : TenNhom + " (tùy chọn)";
    public ObservableCollection<LinhKien> UngViens { get; } = [];
    public IReadOnlyList<int> CacSoLuong { get; } = [1, 2, 3, 4];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThanhTien), nameof(DaCoChon))]
    private LinhKien? _daChon;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThanhTien))]
    private int _soLuong = 1;

    [ObservableProperty] private MucDoLoi? _mucDo;
    [ObservableProperty] private string? _lyDo;

    public bool DaCoChon => DaChon is not null;
    public decimal ThanhTien => (DaChon?.GiaBan ?? 0) * (ChoNhieu ? SoLuong : 1);

    partial void OnDaChonChanged(LinhKien? value) { if (!_imLang) _khiDoi(); }
    partial void OnSoLuongChanged(int value) { if (!_imLang) _khiDoi(); }

    [RelayCommand]
    private void BoChon() => DaChon = null;

    internal void DatKhongKiemTra(LinhKien lk, int soLuong)
    {
        _imLang = true;
        if (!UngViens.Contains(lk)) UngViens.Add(lk);
        DaChon = lk;
        SoLuong = Math.Clamp(soLuong, 1, 4);
        _imLang = false;
    }

    internal void BoChonKhongKiemTra()
    {
        _imLang = true;
        DaChon = null;
        SoLuong = 1;
        _imLang = false;
    }
}
