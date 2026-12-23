using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Quotation.Abstractions;
using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Quotation.Services;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Domain.Enums;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Quotation.ViewModels;

/// <summary>
/// Soạn / sửa báo giá. Tham số: MaBG (mở báo giá đã lưu) hoặc BaoGiaDto (báo giá mới từ cấu hình / nhân bản / trống).
/// </summary>
public partial class BaoGiaEditViewModel(
    IBaoGiaService baoGiaService,
    ILinhKienService linhKienService,
    ICaiDatService caiDatService,
    IPdfExporter pdfExporter,
    IFilePickerService filePicker,
    IDialogService dialog,
    INavigationService navigation) : BaseViewModel, INavigationAware
{
    private BaoGiaDto _goc = new();
    private CancellationTokenSource? _ctsSdt;
    private bool _dangNap;

    public ObservableCollection<DongBaoGiaViewModel> Dongs { get; } = [];
    public ObservableCollection<LinhKienDto> LinhKiens { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieuDe), nameof(DaLuu))]
    private string _maBG = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieuDe))]
    private string _soBaoGia = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SuaDuoc), nameof(LaChiDoc), nameof(TenTrangThai), nameof(ChoGui), nameof(ChoChot), nameof(ChoHuy))]
    private TrangThaiBaoGia _trangThai;

    [ObservableProperty] private string _tenKhachHang = "";
    [ObservableProperty] private string? _soDienThoai;
    [ObservableProperty] private string? _email;
    /// <summary>Lỗi ô SĐT (null = hợp lệ) – View tô viền đỏ và hiện dòng này dưới ô.</summary>
    [ObservableProperty] private string? _loiSoDienThoai;
    /// <summary>Lỗi ô Email (null = hợp lệ).</summary>
    [ObservableProperty] private string? _loiEmail;
    [ObservableProperty] private string? _diaChi;
    [ObservableProperty] private DateTime? _ngayBaoGia = DateTime.Today;
    /// <summary>Hiệu lực báo giá: lấy tự động theo Cài đặt, không hiện trên form.</summary>
    private DateTime _hieuLucDen = DateTime.Today.AddDays(7);
    /// <summary>Bảo hành đến: để trống cho nhân viên tự nhập.</summary>
    [ObservableProperty] private DateTime? _baoHanhDen;
    [ObservableProperty] private string _chietKhau = "0";
    [ObservableProperty] private string _thueVAT = "10";
    [ObservableProperty] private string? _ghiChu;
    [ObservableProperty] private string? _thongBaoThanhCong;
    [ObservableProperty] private string? _goiYKhach;
    [ObservableProperty] private LinhKienDto? _linhKienThem;

    [ObservableProperty] private decimal _tamTinh;
    [ObservableProperty] private decimal _tienChietKhau;
    [ObservableProperty] private decimal _tienVAT;
    [ObservableProperty] private decimal _tongTien;

    public bool DaLuu => !string.IsNullOrEmpty(MaBG);
    public bool SuaDuoc => TrangThai is TrangThaiBaoGia.Nhap or TrangThaiBaoGia.DaGui;
    public bool LaChiDoc => !SuaDuoc;
    public string TenTrangThai => TrangThaiBaoGiaText.Ten(TrangThai);
    public string TieuDe => DaLuu ? $"Báo giá {SoBaoGia}" : "Báo giá mới (chưa lưu)";
    public string? MoTaPhuongAn => _goc.MucCauHinh is null ? null : "Phương án: " + TrangThaiBaoGiaText.Ten(_goc.MucCauHinh);
    public bool ChoGui => TrangThai == TrangThaiBaoGia.Nhap;
    public bool ChoChot => SuaDuoc;
    public bool ChoHuy => SuaDuoc;

    public async Task OnNavigatedToAsync(object? thamSo)
    {
        await ChayAsync(async () =>
        {
            if (LinhKiens.Count == 0)
                foreach (var lk in await linhKienService.TimKiemAsync(new BoLocLinhKien())) LinhKiens.Add(lk);

            var dto = thamSo switch
            {
                string ma => await baoGiaService.LayAsync(ma) ?? throw new NotFoundException("báo giá", ma),
                BaoGiaDto d => d,
                _ => await baoGiaService.TaoTrongAsync(),
            };
            DoVaoForm(dto);
        });
    }

    private void DoVaoForm(BaoGiaDto dto)
    {
        _dangNap = true;
        _goc = dto;
        MaBG = dto.MaBG;
        SoBaoGia = dto.SoBaoGia;
        TrangThai = dto.TrangThai;
        TenKhachHang = dto.TenKhachHang;
        SoDienThoai = dto.SoDienThoai;
        Email = dto.Email;
        DiaChi = dto.DiaChi;
        NgayBaoGia = dto.NgayBaoGia.Date;
        _hieuLucDen = dto.HieuLucDen.Date;
        BaoHanhDen = dto.BaoHanhDen?.Date;
        LoiSoDienThoai = null;
        LoiEmail = null;
        ChietKhau = NhapLieu.DinhDangTien(dto.ChietKhau);
        ThueVAT = dto.ThueVAT.ToString("0.##", CultureInfo.InvariantCulture);
        GhiChu = dto.GhiChu;
        GoiYKhach = null;
        Dongs.Clear();
        foreach (var d in dto.Dong) Dongs.Add(new DongBaoGiaViewModel(d, TinhTong, XoaDong));
        OnPropertyChanged(nameof(MoTaPhuongAn));
        _dangNap = false;
        TinhTong();
    }

    // ================= Tổng tiền (cập nhật ngay khi sửa) =================
    partial void OnChietKhauChanged(string value) => TinhTong();
    partial void OnThueVATChanged(string value) => TinhTong();

    private void TinhTong()
    {
        if (_dangNap) return;
        TamTinh = Dongs.Sum(d => d.ThanhTien);
        TienChietKhau = Math.Min(NhapLieu.DocTienTuyChon(ChietKhau) ?? 0, TamTinh);
        var vat = decimal.TryParse(ThueVAT?.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : 0;
        TienVAT = Math.Round((TamTinh - TienChietKhau) * vat / 100m, 0);
        TongTien = TamTinh - TienChietKhau + TienVAT;
    }

    // ================= Khách hàng: nhập SĐT tự điền khách cũ =================
    partial void OnSoDienThoaiChanged(string? value)
    {
        if (_dangNap) return;
        LoiSoDienThoai = KiemTraSoDienThoai(value);
        _ctsSdt?.Cancel();
        var cts = _ctsSdt = new CancellationTokenSource();
        _ = TimKhachAsync(value, cts.Token);
    }

    partial void OnEmailChanged(string? value)
    {
        if (_dangNap) return;
        LoiEmail = KiemTraEmail(value);
    }

    private static string? KiemTraSoDienThoai(string? sdt)
        => string.IsNullOrEmpty(sdt) || KiemTraLienHe.SoDienThoaiHopLe(sdt) ? null : KiemTraLienHe.LoiSoDienThoai;

    private static string? KiemTraEmail(string? email)
        => string.IsNullOrWhiteSpace(email) || KiemTraLienHe.EmailHopLe(email) ? null : KiemTraLienHe.LoiEmail;

    private async Task TimKhachAsync(string? sdt, CancellationToken ct)
    {
        try
        {
            await Task.Delay(400, ct);
            if (!KiemTraLienHe.SoDienThoaiHopLe(sdt)) { GoiYKhach = null; return; }
            var kh = await baoGiaService.TimKhachHangAsync(sdt, ct);
            if (kh is null) { GoiYKhach = null; return; }
            if (string.IsNullOrWhiteSpace(TenKhachHang))
            {
                TenKhachHang = kh.HoTen;
                if (string.IsNullOrWhiteSpace(Email)) Email = kh.Email;
                DiaChi ??= kh.DiaChi;
                GoiYKhach = $"Khách cũ ({kh.MaKH}) – đã điền sẵn thông tin.";
            }
            else
            {
                GoiYKhach = $"SĐT này thuộc khách \"{kh.HoTen}\" ({kh.MaKH}).";
            }
        }
        catch (TaskCanceledException)
        {
            // gõ tiếp
        }
    }

    // ================= Dòng báo giá =================
    [RelayCommand]
    private Task ThemDongAsync() => ChayAsync(async () =>
    {
        if (LinhKienThem is null) throw new ValidationException("Chọn linh kiện cần thêm.");
        var daCo = Dongs.FirstOrDefault(d => d.MaLK == LinhKienThem.MaLK);
        if (daCo is not null)
        {
            daCo.SoLuong = (daCo.SoLuongSo + 1).ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            Dongs.Add(new DongBaoGiaViewModel(await baoGiaService.TaoDongAsync(LinhKienThem.MaLK), TinhTong, XoaDong));
            TinhTong();
        }
        LinhKienThem = null;
    });

    private void XoaDong(DongBaoGiaViewModel d)
    {
        Dongs.Remove(d);
        TinhTong();
    }

    private BaoGiaDto ThuThap()
    {
        var loi = Dongs.FirstOrDefault(d => d.SoLuongSo <= 0);
        if (loi is not null) throw new ValidationException($"Số lượng của \"{loi.TenLK}\" phải là số nguyên lớn hơn 0.");
        if (NgayBaoGia is null) throw new ValidationException("Chưa chọn ngày báo giá.");
        // SĐT / email sai thì không cho lưu hay xuất file (ô tương ứng đang viền đỏ)
        LoiSoDienThoai = KiemTraSoDienThoai(SoDienThoai);
        LoiEmail = KiemTraEmail(Email);
        if (LoiSoDienThoai is not null) throw new ValidationException(LoiSoDienThoai);
        if (LoiEmail is not null) throw new ValidationException(LoiEmail);
        if (!decimal.TryParse(ThueVAT?.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var vat))
            throw new ValidationException("VAT phải là số (ví dụ 10).");

        var ngay = NgayBaoGia.Value.Date == _goc.NgayBaoGia.Date ? _goc.NgayBaoGia : NgayBaoGia.Value.Date.Add(DateTime.Now.TimeOfDay);
        return new BaoGiaDto
        {
            MaBG = MaBG, SoBaoGia = SoBaoGia, MaKH = _goc.MaKH, TenKhachHang = TenKhachHang, SoDienThoai = SoDienThoai,
            Email = Email, DiaChi = DiaChi, MaHoSo = _goc.MaHoSo, MucCauHinh = _goc.MucCauHinh, NgayBaoGia = ngay,
            HieuLucDen = _hieuLucDen < NgayBaoGia.Value.Date ? NgayBaoGia.Value.Date : _hieuLucDen, BaoHanhDen = BaoHanhDen?.Date, ChietKhau = NhapLieu.DocTienTuyChon(ChietKhau) ?? 0, ThueVAT = vat, TrangThai = TrangThai,
            GhiChu = GhiChu, NguoiLap = _goc.NguoiLap, PhienBan = _goc.PhienBan, Dong = Dongs.Select(d => d.SangDto()).ToList(),
        };
    }

    // ================= Lưu, trạng thái, nhân bản =================
    private async Task<string> LuuNoiBoAsync()
    {
        if (!SuaDuoc) return MaBG;
        var ma = await baoGiaService.LuuAsync(ThuThap());
        DoVaoForm((await baoGiaService.LayAsync(ma))!);
        return ma;
    }

    [RelayCommand]
    private Task LuuAsync() => ChayAsync(async () =>
    {
        ThongBaoThanhCong = null;
        await LuuNoiBoAsync();
        ThongBaoThanhCong = $"Đã lưu báo giá {SoBaoGia}.";
    });

    [RelayCommand]
    private Task DoiTrangThaiAsync(string? moi) => ChayAsync(async () =>
    {
        if (!Enum.TryParse<TrangThaiBaoGia>(moi, out var tt)) return;
        if (tt == TrangThaiBaoGia.Huy && !dialog.XacNhan("Hủy báo giá này? Báo giá đã hủy không sửa được (vẫn nhân bản được).", "Hủy báo giá"))
            return;
        ThongBaoThanhCong = null;
        var ma = await LuuNoiBoAsync();
        await baoGiaService.DoiTrangThaiAsync(ma, tt);
        DoVaoForm((await baoGiaService.LayAsync(ma))!);
        ThongBaoThanhCong = $"Báo giá {SoBaoGia}: {TenTrangThai}.";
    });

    [RelayCommand]
    private Task NhanBanAsync() => ChayAsync(async () =>
    {
        var ma = DaLuu ? MaBG : await LuuNoiBoAsync();
        DoVaoForm(await baoGiaService.NhanBanAsync(ma));
        ThongBaoThanhCong = "Đã tạo bản sao (chưa lưu) với giá bán hiện tại.";
    });

    // ================= Xuất file =================
    private string TenFileGoiY(string duoi)
    {
        var ten = string.Concat($"{SoBaoGia}_{TenKhachHang}".Split(System.IO.Path.GetInvalidFileNameChars())).Trim();
        return (string.IsNullOrWhiteSpace(ten) ? "BaoGia" : ten) + duoi;
    }

    [RelayCommand]
    private Task XemTruocAsync() => ChayAsync(async () =>
    {
        // Xem trước không cần lưu: in thẳng dữ liệu đang soạn ra PDF tạm rồi mở bằng trình đọc PDF
        var dto = ThuThap();
        if (string.IsNullOrEmpty(dto.SoBaoGia)) dto.SoBaoGia = "(chưa lưu)";
        var file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"XemTruoc_{Guid.NewGuid():N}.pdf");
        await pdfExporter.XuatBaoGiaAsync(dto, await caiDatService.LayThongTinInAsync(), file);
        MoFile.Mo(file);
    });

    [RelayCommand]
    private Task XuatPdfAsync() => XuatAsync(".pdf", "PDF|*.pdf", baoGiaService.XuatPdfAsync);

    [RelayCommand]
    private Task XuatExcelAsync() => XuatAsync(".xlsx", "Excel|*.xlsx", baoGiaService.XuatExcelAsync);

    private Task XuatAsync(string duoi, string boLoc, Func<string, string, CancellationToken, Task> xuat) => ChayAsync(async () =>
    {
        ThongBaoThanhCong = null;
        var ma = await LuuNoiBoAsync();
        var file = filePicker.ChonFileLuu(boLoc, TenFileGoiY(duoi), "Lưu báo giá");
        if (file is null) return;
        await xuat(ma, file, default);
        ThongBaoThanhCong = $"Đã xuất {System.IO.Path.GetFileName(file)}.";
        if (dialog.XacNhan($"Đã lưu file:\n{file}\n\nMở file ngay?", "Xuất báo giá")) MoFile.Mo(file);
    });

    [RelayCommand]
    private Task QuayLaiAsync() => navigation.NavigateToAsync<LichSuBaoGiaViewModel>();
}

/// <summary>Một dòng trong bảng báo giá (sửa số lượng trực tiếp).</summary>
public partial class DongBaoGiaViewModel : ObservableObject
{
    private readonly DongBaoGiaDto _dto;
    private readonly Action _khiDoi;
    private readonly Action<DongBaoGiaViewModel> _xoa;

    public DongBaoGiaViewModel(DongBaoGiaDto dto, Action khiDoi, Action<DongBaoGiaViewModel> xoa)
    {
        _dto = dto;
        _khiDoi = khiDoi;
        _xoa = xoa;
        _soLuong = dto.SoLuong.ToString(CultureInfo.InvariantCulture);
    }

    public string MaLK => _dto.MaLK;
    public string TenLK => _dto.TenLK;
    public string? Anh => _dto.Anh;
    public decimal DonGia => _dto.DonGia;
    public int BaoHanhThang => _dto.BaoHanhThang;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThanhTien), nameof(SoLuongSo))]
    private string _soLuong;

    public int SoLuongSo => int.TryParse(SoLuong, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0;
    public decimal ThanhTien => DonGia * Math.Max(0, SoLuongSo);

    partial void OnSoLuongChanged(string value) => _khiDoi();

    [RelayCommand]
    private void Xoa() => _xoa(this);

    public DongBaoGiaDto SangDto() => new()
    {
        MaLK = MaLK, TenLK = TenLK, Anh = Anh, DonGia = DonGia, BaoHanhThang = BaoHanhThang, SoLuong = SoLuongSo,
    };
}
