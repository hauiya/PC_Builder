using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Quotation.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Recommendation.Abstractions;
using PCManagement.Application.Recommendation.Dtos;
using PCManagement.Application.Recommendation.Messages;
using PCManagement.Application.Recommendation.Services;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Recommendation;
using PCManagement.Domain.Enums;
using PCManagement.WPF.Common;
using PCManagement.WPF.Features.Quotation.ViewModels;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Advisor.ViewModels;

/// <summary>
/// Màn Tư vấn cấu hình (REC): nhập ngân sách + hồ sơ nhu cầu → 2 phương án Khuyến nghị / Nâng cấp; đổi từng linh kiện,
/// kiểm tra lại và cập nhật tổng tiền ngay. Singleton để quay lại vẫn còn kết quả đang tư vấn.
/// </summary>
public partial class TuVanCauHinhViewModel(
    IRecommendationService recommendation,
    IHoSoNhuCauService hoSoService,
    IBaoGiaService baoGiaService,
    INavigationService navigation,
    ISoSanhCauHinhService soSanhService,
    IFilePickerService filePicker,
    IDialogService dialog) : BaseViewModel, INavigationAware
{
    private bool _daNap;
    private string? _maHoSoDaDeXuat;
    private string _tenHoSoDaDeXuat = "";
    private decimal _nganSachDaDeXuat;

    public ObservableCollection<HoSoNhuCau> HoSos { get; } = [];
    public ObservableCollection<CotCauHinhViewModel> Cots { get; } =
    [
        new(MucCauHinh.KhuyenNghi, "Khuyến nghị", "Trong ngân sách – tận dụng sát ngân sách, cân bằng giá và hiệu năng"),
        new(MucCauHinh.CaoCap, "Nâng cấp", "Linh kiện tốt hơn cho nhu cầu – đắt hơn Khuyến nghị khoảng 20–30%"),
    ];

    [ObservableProperty] private string _nganSach = "20.000.000";
    [ObservableProperty] private HoSoNhuCau? _hoSoDangChon;
    [ObservableProperty] private bool _coKetQua;
    [ObservableProperty] private string? _canhBaoNganSach;
    [ObservableProperty] private string? _thongBaoKhongDeXuat;

    private bool _daDangKy;

    public async Task OnNavigatedToAsync(object? thamSo)
    {
        if (!_daDangKy)
        {
            WeakReferenceMessenger.Default.Register<TuVanCauHinhViewModel, HoSoNhuCauDaThayDoiMessage>(this, (vm, _) => vm._daNap = false);
            _daDangKy = true;
        }
        if (_daNap) return;
        await ChayAsync(async () =>
        {
            var dangChon = HoSoDangChon?.MaHoSo ?? "GAMEAAA";
            HoSos.Clear();
            foreach (var h in await hoSoService.LayTatCaAsync()) HoSos.Add(h);
            HoSoDangChon = HoSos.FirstOrDefault(h => h.MaHoSo == dangChon) ?? HoSos.FirstOrDefault();
            _daNap = true;
        });
    }

    [RelayCommand]
    private Task DeXuatAsync() => ChayAsync(async () =>
    {
        if (HoSoDangChon is null) throw new ValidationException("Chưa chọn nhu cầu sử dụng.");
        var nganSach = NhapLieu.DocTien(NganSach, "ngân sách");
        NganSach = NhapLieu.DinhDangTien(nganSach);

        var kq = await recommendation.DeXuatAsync(new YeuCauDeXuat
        {
            NganSach = nganSach,
            MaHoSo = HoSoDangChon.MaHoSo,
        });
        _maHoSoDaDeXuat = HoSoDangChon.MaHoSo;
        _tenHoSoDaDeXuat = HoSoDangChon.TenHoSo;

        ThongBaoKhongDeXuat = kq.ThongBao;
        CanhBaoNganSach = kq is { DuNganSach: false, NangCap: not null }
            ? $"Ngân sách {NhapLieu.DinhDangTien(nganSach)} ₫ thấp hơn cấu hình rẻ nhất đạt yêu cầu cho \"{HoSoDangChon.TenHoSo}\" " +
              $"({NhapLieu.DinhDangTien(kq.NangCap.TongTien)} ₫). Cần thêm {NhapLieu.DinhDangTien(kq.SoTienThieu)} ₫ – " +
              "cột Nâng cấp là cấu hình rẻ nhất đáp ứng đủ yêu cầu để khách cân nhắc."
            : null;

        var cotKN = Cots[0];
        var cotNC = Cots[1];
        // Khuyến nghị chỉ hiện khi tổng ≤ ngân sách; không có thì báo số tiền cần thêm
        cotKN.DatPhuongAn(kq.KhuyenNghi,
            kq.DuNganSach ? null : $"Không có cấu hình nào trong ngân sách. Cần thêm {NhapLieu.DinhDangTien(kq.SoTienThieu)} ₫.");
        cotNC.DatPhuongAn(kq.NangCap, kq.ThongBaoNangCap);
        cotKN.GhiChuNganSach = $"Ngân sách {NhapLieu.DinhDangTien(nganSach)} ₫";
        _nganSachDaDeXuat = nganSach;
        SoSanhVoiKhuyenNghi();
        CoKetQua = kq.KhuyenNghi is not null || kq.NangCap is not null;
    });

    /// <summary>Chênh lệch giá và đánh dấu linh kiện khác so với cột Khuyến nghị.</summary>
    private void SoSanhVoiKhuyenNghi()
    {
        var kn = Cots[0].CauHinh;
        foreach (var cot in Cots) cot.SoSanhVoi(cot == Cots[0] ? null : kn, _nganSachDaDeXuat);
    }

    // ================= Đổi linh kiện =================
    public ObservableCollection<LuaChonThayTheViewModel> ThayThes { get; } = [];
    [ObservableProperty] private bool _hienBangDoi;
    [ObservableProperty] private string? _tieuDeBangDoi;
    private DongCauHinhViewModel? _dongDangDoi;

    [RelayCommand]
    private Task DoiLinhKienAsync(DongCauHinhViewModel? dong) => ChayAsync(async () =>
    {
        if (dong?.Cot.CauHinh is not { } ch) return;
        _dongDangDoi = dong;
        TieuDeBangDoi = $"Đổi {dong.TenNhom} – cột {dong.Cot.Ten}";
        var ds = await recommendation.LayDanhSachThayTheAsync(ch, dong.MaNhom, _maHoSoDaDeXuat);
        ThayThes.Clear();
        foreach (var l in ds) ThayThes.Add(new LuaChonThayTheViewModel(l, l.LinhKien.MaLK == dong.MaLK));
        HienBangDoi = true;
    });

    [RelayCommand]
    private Task ChonThayTheAsync(LuaChonThayTheViewModel? luaChon) => ChayAsync(async () =>
    {
        if (luaChon is null || _dongDangDoi?.Cot.CauHinh is not { } goc) return;
        var ch = goc.SaoChep();
        BoChonLinhKien.DatNhom(ch, _dongDangDoi.MaNhom, luaChon.LinhKien);
        var pa = await recommendation.DanhGiaAsync(ch, _maHoSoDaDeXuat);
        _dongDangDoi.Cot.DatPhuongAn(pa, null);
        SoSanhVoiKhuyenNghi();
        HienBangDoi = false;
    });

    [RelayCommand]
    private void DongBangDoi() => HienBangDoi = false;

    [RelayCommand]
    private Task TaoBaoGiaAsync(CotCauHinhViewModel? cot) => ChayAsync(async () =>
    {
        if (cot?.CauHinh is not { } ch) return;
        var bg = await baoGiaService.TaoTuCauHinhAsync(ch, _maHoSoDaDeXuat, cot.Muc);
        await navigation.NavigateToAsync<BaoGiaEditViewModel>(bg);
    });

    /// <summary>Xuất hai phương án đang hiện trên màn hình (kể cả linh kiện nhân viên vừa đổi) thành bảng so sánh PDF.</summary>
    [RelayCommand]
    private Task XuatSoSanhAsync() => ChayAsync(() =>
    {
        var ss = soSanhService.Lap(_tenHoSoDaDeXuat, _nganSachDaDeXuat, Cots[0].LayPhuongAn(), Cots[1].LayPhuongAn());
        return XuatBaoCao.LuuAsync(filePicker, dialog, $"SoSanhCauHinh_{DateTime.Now:yyyy-MM-dd_HHmm}", ".pdf",
            file => soSanhService.XuatPdfAsync(ss, file));
    });

    [RelayCommand]
    private Task MoGhepThuCongAsync(CotCauHinhViewModel? cot)
        => navigation.NavigateToAsync<GhepThuCongViewModel>(cot?.CauHinh?.SaoChep());
}

/// <summary>Một cột phương án (Khuyến nghị / Nâng cấp).</summary>
public partial class CotCauHinhViewModel(MucCauHinh muc, string ten, string mucTieu) : ObservableObject
{
    private static readonly (string Ma, string Ten)[] CacNhom =
    [
        (MaNhomLinhKien.CPU, "CPU"), (MaNhomLinhKien.Mainboard, "Mainboard"), (MaNhomLinhKien.RAM, "RAM"),
        (MaNhomLinhKien.VGA, "VGA"), (MaNhomLinhKien.OCung, "Ổ cứng"), (MaNhomLinhKien.PSU, "Nguồn"),
        (MaNhomLinhKien.Case, "Case"), (MaNhomLinhKien.TanNhiet, "Tản nhiệt"),
    ];

    public MucCauHinh Muc { get; } = muc;
    public string Ten { get; } = ten;
    public string MucTieu { get; } = mucTieu;
    public bool LaKhuyenNghi => Muc == MucCauHinh.KhuyenNghi;

    public CauHinh? CauHinh { get; private set; }
    public ObservableCollection<DongCauHinhViewModel> Dongs { get; } = [];
    public ObservableCollection<KetQuaKiemTra> KetQuas { get; } = [];

    [ObservableProperty] private bool _coDuLieu;
    [ObservableProperty] private string? _thongBaoTrong;
    [ObservableProperty] private decimal _tongTien;
    [ObservableProperty] private MucDoLoi? _trangThai;
    [ObservableProperty] private string? _tenTrangThai;
    [ObservableProperty] private string? _chenhLech;
    [ObservableProperty] private string? _ghiChuNganSach;
    /// <summary>"Cần thêm X ₫" khi tổng tiền vượt ngân sách khách (hiện nổi bật màu cam).</summary>
    [ObservableProperty] private string? _canThem;

    public void DatPhuongAn(PhuongAn? pa, string? thongBaoKhiTrong)
    {
        CauHinh = pa?.CauHinh;
        CoDuLieu = pa is not null;
        ThongBaoTrong = pa is null ? thongBaoKhiTrong : null;
        Dongs.Clear();
        KetQuas.Clear();
        if (pa is null) return;

        TongTien = pa.TongTien;
        TrangThai = pa.TrangThai;
        TenTrangThai = pa.TrangThai switch
        {
            MucDoLoi.Loi => $"{pa.KetQuaKiemTra.Count(k => k.LaLoi())} lỗi không tương thích",
            MucDoLoi.CanhBao => $"Tương thích, {pa.KetQuaKiemTra.Count} lưu ý",
            _ => "Tương thích",
        };
        foreach (var k in pa.KetQuaKiemTra) KetQuas.Add(k);

        var ch = pa.CauHinh;
        foreach (var (ma, tenNhom) in CacNhom)
        {
            LinhKien? lk = ma switch
            {
                MaNhomLinhKien.CPU => ch.CPU, MaNhomLinhKien.Mainboard => ch.Mainboard, MaNhomLinhKien.RAM => ch.RAMs.FirstOrDefault(),
                MaNhomLinhKien.VGA => ch.VGA, MaNhomLinhKien.OCung => ch.OCungs.FirstOrDefault(), MaNhomLinhKien.PSU => ch.PSU,
                MaNhomLinhKien.Case => ch.Case, _ => ch.TanNhiet,
            };
            var soLuong = ma switch { MaNhomLinhKien.RAM => ch.RAMs.Count, MaNhomLinhKien.OCung => ch.OCungs.Count, _ => 1 };
            var lienQuan = pa.KetQuaKiemTra.Where(k => k.LienQuan(ma)).ToList();
            Dongs.Add(new DongCauHinhViewModel(this, ma, tenNhom, lk, Math.Max(1, soLuong))
            {
                MucDo = lienQuan.Count > 0 ? lienQuan.Max(k => k.MucDo) : lk is null ? null : MucDoLoi.Hop,
                LyDo = lienQuan.Count > 0 ? string.Join("\n", lienQuan.Select(k => $"[{k.MaQuyTac}] {k.LyDo}")) : lk is null ? null : "Tương thích",
            });
        }
    }

    public PhuongAn? LayPhuongAn()
        => CauHinh is null ? null : new PhuongAn { Muc = Muc, CauHinh = CauHinh, KetQuaKiemTra = [.. KetQuas] };

    public void SoSanhVoi(CauHinh? khuyenNghi, decimal nganSach)
    {
        if (!CoDuLieu) { ChenhLech = null; CanThem = null; return; }
        CanThem = nganSach > 0 && TongTien > nganSach
            ? $"Vượt ngân sách – cần thêm {NhapLieu.DinhDangTien(TongTien - nganSach)} ₫"
            : null;
        if (khuyenNghi is null)
        {
            ChenhLech = LaKhuyenNghi ? GhiChuNganSach : null;
            foreach (var d in Dongs) d.KhacKhuyenNghi = false;
            return;
        }
        var chenh = TongTien - khuyenNghi.TinhTongTien();
        var phanTram = khuyenNghi.TinhTongTien() > 0 ? chenh * 100m / khuyenNghi.TinhTongTien() : 0;
        ChenhLech = chenh == 0 ? "Bằng Khuyến nghị"
            : $"{(chenh > 0 ? "+" : "−")}{NhapLieu.DinhDangTien(Math.Abs(chenh))} ₫ ({Math.Abs(phanTram):0}%) so với Khuyến nghị";
        foreach (var d in Dongs)
        {
            var maKN = d.MaNhom switch
            {
                MaNhomLinhKien.CPU => khuyenNghi.CPU?.MaLK, MaNhomLinhKien.Mainboard => khuyenNghi.Mainboard?.MaLK,
                MaNhomLinhKien.RAM => khuyenNghi.RAMs.FirstOrDefault()?.MaLK, MaNhomLinhKien.VGA => khuyenNghi.VGA?.MaLK,
                MaNhomLinhKien.OCung => khuyenNghi.OCungs.FirstOrDefault()?.MaLK, MaNhomLinhKien.PSU => khuyenNghi.PSU?.MaLK,
                MaNhomLinhKien.Case => khuyenNghi.Case?.MaLK, _ => khuyenNghi.TanNhiet?.MaLK,
            };
            d.KhacKhuyenNghi = d.MaLK != maKN;
        }
    }
}

/// <summary>Một dòng linh kiện trong cột.</summary>
public partial class DongCauHinhViewModel(CotCauHinhViewModel cot, string maNhom, string tenNhom, LinhKien? linhKien, int soLuong)
    : ObservableObject
{
    public CotCauHinhViewModel Cot { get; } = cot;
    public string MaNhom { get; } = maNhom;
    public string TenNhom { get; } = tenNhom;
    public string? MaLK => linhKien?.MaLK;
    public string TenLK => linhKien is null ? "(không có)" : soLuong > 1 ? $"{linhKien.TenLK} ×{soLuong}" : linhKien.TenLK;
    public decimal? ThanhTien => linhKien is null ? null : linhKien.GiaBan * soLuong;
    public bool CoLinhKien => linhKien is not null;

    [ObservableProperty] private MucDoLoi? _mucDo;
    [ObservableProperty] private string? _lyDo;
    [ObservableProperty] private bool _khacKhuyenNghi;
}

public class LuaChonThayTheViewModel(LuaChonThayThe luaChon, bool laHienTai)
{
    public LinhKien LinhKien => luaChon.LinhKien;
    public MucDoLoi MucDo => luaChon.MucDo;
    public string? LyDo => luaChon.LyDo ?? "Tương thích";
    public bool LaHienTai { get; } = laHienTai;
    public string ChenhLech => LaHienTai ? "Đang dùng"
        : luaChon.ChenhLech == 0 ? "±0 ₫"
        : $"{(luaChon.ChenhLech > 0 ? "+" : "−")}{NhapLieu.DinhDangTien(Math.Abs(luaChon.ChenhLech))} ₫";
}
