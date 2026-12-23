using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Import.Abstractions;
using PCManagement.Application.Import.Models;
using PCManagement.Domain.Entities.Import;
using PCManagement.WPF.Common;
using PCManagement.WPF.Features.Catalog.ViewModels;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Import.ViewModels;

/// <summary>Một ô trên thanh bước: 0 = chưa tới, 1 = đang ở, 2 = đã qua.</summary>
public record BuocHienThi(int So, string Ten, int TrangThai);

/// <summary>Một lựa chọn trong combobox (Ma null = "không dùng / không có").</summary>
public record LuaChon(string Ten, string? Ma);

/// <summary>
/// Wizard nhập bảng giá NPP 5 bước. Không ghi CSDL cho tới khi bấm "Ghi vào CSDL" ở bước 5.
/// </summary>
public partial class ImportWizardViewModel(
    IImportService importService,
    IDanhMucService danhMucService,
    IFilePickerService filePicker,
    IDialogService dialog,
    INavigationService navigation) : BaseViewModel, INavigationAware
{
    private static readonly string[] TenBuoc = ["Chọn file", "Ánh xạ cột", "Ghép trùng", "Xem trước", "Xác nhận"];
    private const string KhongDung = "(không dùng)";

    private BangDuLieuTho? _bang;
    private AnhXaCot? _anhXa;
    private IReadOnlyList<DongXemTruoc> _xemTruoc = [];

    public ObservableCollection<BuocHienThi> CacBuoc { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LaBuoc1), nameof(LaBuoc2), nameof(LaBuoc3), nameof(LaBuoc4), nameof(LaBuoc5),
        nameof(HienNutQuayLai), nameof(HienNutTiep))]
    private int _buoc = 1;

    public bool LaBuoc1 => Buoc == 1;
    public bool LaBuoc2 => Buoc == 2;
    public bool LaBuoc3 => Buoc == 3;
    public bool LaBuoc4 => Buoc == 4;
    public bool LaBuoc5 => Buoc == 5;
    public bool HienNutQuayLai => Buoc is > 1 and < 5 || (Buoc == 5 && KetQua is null);
    public bool HienNutTiep => Buoc < 5;

    partial void OnBuocChanged(int value) => CapNhatThanhBuoc();

    private void CapNhatThanhBuoc()
    {
        CacBuoc.Clear();
        for (var i = 0; i < TenBuoc.Length; i++)
            CacBuoc.Add(new BuocHienThi(i + 1, TenBuoc[i], i + 1 < Buoc ? 2 : i + 1 == Buoc ? 1 : 0));
    }

    // ================= Bước 1: nhà phân phối + file =================
    public ObservableCollection<NhaPhanPhoi> NhaPhanPhois { get; } = [];
    [ObservableProperty] private NhaPhanPhoi? _nppDangChon;
    [ObservableProperty] private string _tenNppMoi = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TenFile))]
    private string? _duongDanFile;
    [ObservableProperty] private string? _thongTinFile;

    public async Task OnNavigatedToAsync(object? thamSo)
    {
        CapNhatThanhBuoc();
        await ChayAsync(NapNhaPhanPhoiAsync);
    }

    private async Task NapNhaPhanPhoiAsync()
    {
        var chon = NppDangChon?.MaNPP;
        NhaPhanPhois.Clear();
        foreach (var n in await importService.LayNhaPhanPhoiAsync()) NhaPhanPhois.Add(n);
        NppDangChon = NhaPhanPhois.FirstOrDefault(n => n.MaNPP == chon) ?? NhaPhanPhois.FirstOrDefault();
    }

    [RelayCommand]
    private Task ThemNppAsync() => ChayAsync(async () =>
    {
        var npp = await importService.ThemNhaPhanPhoiAsync(TenNppMoi);
        TenNppMoi = "";
        await NapNhaPhanPhoiAsync();
        NppDangChon = NhaPhanPhois.FirstOrDefault(n => n.MaNPP == npp.MaNPP);
    });

    [RelayCommand]
    private Task ChonFileAsync() => ChayAsync(async () =>
    {
        var file = filePicker.ChonFileMo("Bảng giá (*.xlsx, *.xls, *.csv)|*.xlsx;*.xls;*.csv|Tất cả|*.*", "Chọn file báo giá của nhà phân phối");
        if (file is null) return;

        DuongDanFile = null;
        ThongTinFile = null;
        _bang = null;
        _bang = await importService.DocFileAsync(file);
        DuongDanFile = file;
        ThongTinFile = $"{_bang.Dong.Count} dòng dữ liệu, {_bang.TieuDeCot.Count} cột · dòng tiêu đề bảng: dòng {_bang.DongTieuDe}";
    });

    // ================= Bước 2: ánh xạ cột =================
    public ObservableCollection<string> CotFile { get; } = [];
    public ObservableCollection<TruongAnhXaViewModel> Truongs { get; } = [];
    public ObservableCollection<LuaChon> NhomMacDinhs { get; } = [];
    [ObservableProperty] private LuaChon? _nhomMacDinh;
    [ObservableProperty] private string _tyLeLai = "12";
    [ObservableProperty] private bool _capNhatGiaBan;
    [ObservableProperty] private DataTable? _bangMau;

    /// <summary>Tên cột thật của file cho bảng xem dữ liệu thô (DataTable dùng tên C0, C1… để binding an toàn).</summary>
    public IReadOnlyList<string> TieuDeMau => _bang?.TieuDeCot ?? [];

    private async Task ChuanBiBuoc2Async()
    {
        var bang = _bang!;
        var goiY = await importService.GoiYAnhXaAsync(bang, NppDangChon!.MaNPP);

        CotFile.Clear();
        CotFile.Add(KhongDung);
        foreach (var c in bang.TieuDeCot) CotFile.Add(c);

        Truongs.Clear();
        foreach (var (khoa, nhan, batBuoc) in AnhXaCot.DanhSachTruong)
            Truongs.Add(new TruongAnhXaViewModel(khoa, nhan, batBuoc) { Cot = goiY.LayCot(khoa) ?? KhongDung });

        NhomMacDinhs.Clear();
        NhomMacDinhs.Add(new LuaChon("(không có – lấy theo cột Nhóm)", null));
        foreach (var n in await danhMucService.LayNhomAsync()) NhomMacDinhs.Add(new LuaChon(n.TenNhom, n.MaNhom));
        NhomMacDinh = NhomMacDinhs.FirstOrDefault(n => n.Ma == goiY.MaNhomMacDinh) ?? NhomMacDinhs[0];
        TyLeLai = goiY.TyLeLai.ToString(CultureInfo.InvariantCulture);
        CapNhatGiaBan = goiY.CapNhatGiaBan;

        // 8 dòng đầu để người dùng nhìn và chọn cột cho đúng
        var dt = new DataTable();
        for (var c = 0; c < bang.TieuDeCot.Count; c++) dt.Columns.Add("C" + c);
        foreach (var dong in bang.Dong.Take(8)) dt.Rows.Add(dong.Cast<object?>().ToArray());
        OnPropertyChanged(nameof(TieuDeMau));
        BangMau = dt;
    }

    private AnhXaCot TaoAnhXa()
    {
        if (!decimal.TryParse(TyLeLai.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var lai))
            throw new ValidationException("Tỷ lệ lãi phải là số (ví dụ 12).");

        var ax = new AnhXaCot { MaNhomMacDinh = NhomMacDinh?.Ma, TyLeLai = lai, CapNhatGiaBan = CapNhatGiaBan };
        foreach (var t in Truongs.Where(t => t.Cot != KhongDung)) ax.TruongSangCot[t.Khoa] = t.Cot;

        var trungCot = ax.TruongSangCot.GroupBy(x => x.Value).FirstOrDefault(g => g.Count() > 1);
        if (trungCot is not null)
            throw new ValidationException($"Cột \"{trungCot.Key}\" đang được chọn cho nhiều trường.");
        foreach (var t in Truongs.Where(t => t.BatBuoc && t.Cot == KhongDung))
            throw new ValidationException($"Chưa chọn cột cho \"{t.Nhan}\".");
        return ax;
    }

    // ================= Bước 3: ghép trùng =================
    [ObservableProperty] private int _tienDo;
    [ObservableProperty] private bool _dangGhep;
    [ObservableProperty] private string? _tomTatGhep;
    [ObservableProperty] private int _soDoiGia;
    [ObservableProperty] private int _soKhongDoi;
    [ObservableProperty] private int _soMoi;
    [ObservableProperty] private int _soLoi;
    [ObservableProperty] private int _soHangMoi;
    public ObservableCollection<DongXemTruoc> DongLois { get; } = [];

    private async Task GhepTrungAsync()
    {
        DangGhep = true;
        TienDo = 0;
        try
        {
            _xemTruoc = await importService.XemTruocAsync(_bang!, _anhXa!, new Progress<int>(p => TienDo = p));
        }
        finally
        {
            DangGhep = false;
        }

        SoDoiGia = _xemTruoc.Count(d => d.Loai == LoaiThayDoi.DoiGia);
        SoKhongDoi = _xemTruoc.Count(d => d.Loai == LoaiThayDoi.KhongDoi);
        SoMoi = _xemTruoc.Count(d => d.Loai == LoaiThayDoi.Moi);
        SoLoi = _xemTruoc.Count(d => d.Loai == LoaiThayDoi.Loi);
        SoHangMoi = _xemTruoc.Where(d => d.HangMoi).Select(d => d.MaHang).Distinct().Count();
        var khop = _xemTruoc.Where(d => d.CachKhop is not null).GroupBy(d => d.CachKhop!)
            .Select(g => $"{g.Count()} theo {g.Key}");
        TomTatGhep = $"Đã kiểm tra {_xemTruoc.Count} dòng. Khớp với linh kiện có sẵn: {string.Join(", ", khop.DefaultIfEmpty("0"))}.";

        DongLois.Clear();
        foreach (var d in _xemTruoc.Where(d => d.Loai == LoaiThayDoi.Loi)) DongLois.Add(d);

        DongXemTruocs.Clear();
        foreach (var d in _xemTruoc) DongXemTruocs.Add(new DongXemTruocViewModel(d, DemDongDaChon));
        DemDongDaChon();
    }

    // ================= Bước 4: xem trước & chọn dòng =================
    public ObservableCollection<DongXemTruocViewModel> DongXemTruocs { get; } = [];
    public IReadOnlyList<LuaChon> BoLocs { get; } =
    [
        new("Tất cả", null), new("Đổi giá", nameof(LoaiThayDoi.DoiGia)), new("Linh kiện mới", nameof(LoaiThayDoi.Moi)),
        new("Không đổi", nameof(LoaiThayDoi.KhongDoi)), new("Lỗi", nameof(LoaiThayDoi.Loi)),
    ];
    [ObservableProperty] private LuaChon? _boLoc;
    [ObservableProperty] private int _soDongDaChon;
    [ObservableProperty] private int _soDoiGiaDaChon;
    [ObservableProperty] private int _soMoiDaChon;

    private ICollectionView? _view;
    public ICollectionView DongHienThi
    {
        get
        {
            if (_view is null)
            {
                _view = CollectionViewSource.GetDefaultView(DongXemTruocs);
                _view.Filter = o => BoLoc?.Ma is not { } ma || ((DongXemTruocViewModel)o).Loai.ToString() == ma;
            }
            return _view;
        }
    }

    partial void OnBoLocChanged(LuaChon? value) => DongHienThi.Refresh();

    private void DemDongDaChon()
    {
        SoDoiGiaDaChon = DongXemTruocs.Count(d => d.DuocChon && d.Loai == LoaiThayDoi.DoiGia);
        SoMoiDaChon = DongXemTruocs.Count(d => d.DuocChon && d.Loai == LoaiThayDoi.Moi);
        SoDongDaChon = SoDoiGiaDaChon + SoMoiDaChon;
    }

    [RelayCommand]
    private void ChonTatCa(string? loai)
    {
        foreach (var d in DongXemTruocs.Where(d => d.CoTheGhi && (loai is null || d.Loai.ToString() == loai)))
            d.DuocChon = true;
    }

    [RelayCommand]
    private void BoChonTatCa()
    {
        foreach (var d in DongXemTruocs) d.DuocChon = false;
    }

    // ================= Bước 5: xác nhận & ghi =================
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DaGhi), nameof(HienNutQuayLai), nameof(HienNutHuy))]
    private KetQuaNhap? _ketQua;

    public bool DaGhi => KetQua is not null;
    public bool HienNutHuy => !DaGhi;
    public string TenFile => System.IO.Path.GetFileName(DuongDanFile ?? "");

    [RelayCommand]
    private Task GhiAsync() => ChayAsync(async () =>
    {
        if (!dialog.XacNhan(
                $"Ghi vào CSDL?\n\n• Cập nhật giá {SoDoiGiaDaChon} linh kiện (lưu lịch sử giá)\n" +
                $"• Thêm {SoMoiDaChon} linh kiện mới\n\nNhà phân phối: {NppDangChon?.TenNPP}\nFile: {TenFile}",
                "Xác nhận nhập dữ liệu"))
        {
            return;
        }
        KetQua = await importService.GhiVaoCsdlAsync(_xemTruoc, _anhXa!, NppDangChon!.MaNPP, TenFile);
    });

    [RelayCommand]
    private void NhapFileKhac()
    {
        _bang = null;
        _anhXa = null;
        _xemTruoc = [];
        DuongDanFile = ThongTinFile = null;
        KetQua = null;
        DongXemTruocs.Clear();
        DongLois.Clear();
        ThongBaoLoi = null;
        Buoc = 1;
    }

    [RelayCommand]
    private Task XemDanhMucAsync() => navigation.NavigateToAsync<LinhKienListViewModel>();

    // ================= Điều hướng giữa các bước =================
    [RelayCommand]
    private Task TiepAsync() => ChayAsync(async () =>
    {
        switch (Buoc)
        {
            case 1:
                if (NppDangChon is null) throw new ValidationException("Chưa chọn nhà phân phối.");
                if (_bang is null) throw new ValidationException("Chưa chọn file báo giá.");
                await ChuanBiBuoc2Async();
                Buoc = 2;
                break;
            case 2:
                _anhXa = TaoAnhXa();
                Buoc = 3;
                await GhepTrungAsync();
                break;
            case 3:
                if (DangGhep) return;
                BoLoc = BoLocs[0];
                Buoc = 4;
                break;
            case 4:
                if (SoDongDaChon == 0) throw new ValidationException("Chưa chọn dòng nào để ghi. Tick vào cột \"Ghi\" của các dòng cần nhập.");
                Buoc = 5;
                break;
        }
    });

    [RelayCommand]
    private void QuayLai()
    {
        if (Buoc > 1 && !DaGhi && !DangGhep)
        {
            ThongBaoLoi = null;
            Buoc--;
        }
    }

    [RelayCommand]
    private void Huy()
    {
        if (Buoc > 1 && !DaGhi && !dialog.XacNhan("Hủy lần nhập này? Chưa có gì được ghi vào CSDL.", "Hủy nhập"))
            return;
        NhapFileKhac();
    }
}

/// <summary>Một dòng ánh xạ ở bước 2: trường của phần mềm ↔ cột trong file.</summary>
public partial class TruongAnhXaViewModel(string khoa, string nhan, bool batBuoc) : ObservableObject
{
    public string Khoa { get; } = khoa;
    public string Nhan { get; } = nhan;
    public bool BatBuoc { get; } = batBuoc;
    public string NhanHienThi => BatBuoc ? Nhan + " *" : Nhan;

    [ObservableProperty] private string _cot = "";
}

/// <summary>Một dòng ở bước 4 (bọc DongXemTruoc để checkbox "Ghi" báo thay đổi lên giao diện).</summary>
public partial class DongXemTruocViewModel : ObservableObject
{
    private readonly DongXemTruoc _dong;
    private readonly Action _khiDoiChon;

    public DongXemTruocViewModel(DongXemTruoc dong, Action khiDoiChon)
    {
        _dong = dong;
        _khiDoiChon = khiDoiChon;
    }

    public bool DuocChon
    {
        get => _dong.DuocChon;
        set
        {
            if (_dong.DuocChon == value || !CoTheGhi) return;
            _dong.DuocChon = value;
            OnPropertyChanged();
            _khiDoiChon();
        }
    }

    public LoaiThayDoi Loai => _dong.Loai;
    public bool CoTheGhi => _dong.CoTheGhi;
    public int SoDong => _dong.SoDong;
    public string TenLK => _dong.TenLK;
    public string? PartNumber => _dong.PartNumber;
    public decimal? GiaNhapCu => _dong.GiaNhapCu;
    public decimal? GiaNhapMoi => _dong.GiaNhapMoi;
    public decimal? GiaBanCu => _dong.GiaBanCu;
    public decimal? GiaBanMoi => _dong.GiaBanMoi;

    public string LoaiText => Loai switch
    {
        LoaiThayDoi.DoiGia => "Đổi giá",
        LoaiThayDoi.Moi => "Mới",
        LoaiThayDoi.KhongDoi => "Không đổi",
        _ => "Lỗi",
    };

    public string NhomHang => string.Join(" · ", new[] { _dong.TenNhom, _dong.TenHang is null ? null : _dong.TenHang + (_dong.HangMoi ? " (hãng mới)" : "") }
        .Where(s => !string.IsNullOrEmpty(s)));

    public string GhiChu => Loai switch
    {
        LoaiThayDoi.Loi => _dong.LyDoLoi ?? "",
        LoaiThayDoi.Moi => _dong.MaNhom is "MANHINH" or "PHUKIEN" ? "Thêm mới" : "Thêm mới, ẩn tới khi bổ sung thông số",
        _ => $"Khớp {_dong.MaLKKhop} theo {_dong.CachKhop}",
    };
}
