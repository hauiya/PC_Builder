using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Catalog.ViewModels;

/// <summary>
/// Form thêm / sửa linh kiện. Tham số: MaLK (sửa) hoặc <see cref="ThemLinhKienMoi"/> (thêm).
/// Ô thông số kỹ thuật được sinh tự động theo nhóm (xem ThongSoMapper.DinhNghia).
/// </summary>
public partial class LinhKienEditViewModel(
    ILinhKienService linhKienService,
    IDanhMucService danhMucService,
    IImageStorage imageStorage,
    IFilePickerService filePicker,
    INavigationService navigation) : BaseViewModel, INavigationAware
{
    private Dictionary<string, string> _thongSoHienTai = new();
    private bool _dangNap;
    private int _phienBan;

    public ObservableCollection<NhomLinhKien> Nhoms { get; } = [];
    public ObservableCollection<Hang> Hangs { get; } = [];
    public ObservableCollection<TruongThongSoViewModel> Truongs { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieuDe))]
    private bool _laThemMoi;

    [ObservableProperty] private string _maLK = "";
    [ObservableProperty] private NhomLinhKien? _nhomDangChon;
    /// <summary>Chọn trong danh sách hoặc gõ tên hãng mới, hãng mới được thêm khi lưu.</summary>
    [ObservableProperty] private string _tenHang = "";
    [ObservableProperty] private string _tenLK = "";
    [ObservableProperty] private string? _partNumber;
    [ObservableProperty] private string _giaBan = "";
    [ObservableProperty] private string _giaNhap = "";
    [ObservableProperty] private string _baoHanhThang = "36";
    [ObservableProperty] private string _soLuongTon = "0";
    [ObservableProperty] private string? _thongSoKhac;
    [ObservableProperty] private bool _daAn;
    [ObservableProperty] private string? _anh;
    [ObservableProperty] private string? _anhHienThi;

    public string TieuDe => LaThemMoi ? "Thêm linh kiện" : $"Sửa linh kiện {MaLK}";
    public bool CoThongSo => Truongs.Count > 0;

    public Task OnNavigatedToAsync(object? thamSo) => ChayAsync(async () =>
    {
        _dangNap = true;
        try
        {
            Nhoms.Clear();
            foreach (var n in await danhMucService.LayNhomAsync()) Nhoms.Add(n);
            Hangs.Clear();
            foreach (var h in await danhMucService.LayHangAsync()) Hangs.Add(h);

            if (thamSo is string maLK)
            {
                var lk = await linhKienService.LayChiTietAsync(maLK) ?? throw new NotFoundException("linh kiện", maLK);
                LaThemMoi = false;
                MaLK = lk.MaLK;
                TenLK = lk.TenLK;
                PartNumber = lk.PartNumber;
                GiaBan = NhapLieu.DinhDangTien(lk.GiaBan);
                GiaNhap = NhapLieu.DinhDangTien(lk.GiaNhap);
                BaoHanhThang = lk.BaoHanhThang.ToString();
                SoLuongTon = lk.SoLuongTon.ToString();
                ThongSoKhac = lk.ThongSoKhac;
                DaAn = lk.DaAn;
                _phienBan = lk.PhienBan;
                Anh = lk.Anh;
                AnhHienThi = lk.AnhHienThi;
                TenHang = lk.TenHang ?? lk.MaHang;
                _thongSoHienTai = lk.ThongSo;
                NhomDangChon = Nhoms.FirstOrDefault(n => n.MaNhom == lk.MaNhom);
            }
            else
            {
                LaThemMoi = true;
                MaLK = "";
                _phienBan = 0;
                _thongSoHienTai = new();
                var maNhom = (thamSo as ThemLinhKienMoi)?.MaNhom;
                NhomDangChon = Nhoms.FirstOrDefault(n => n.MaNhom == maNhom) ?? Nhoms.FirstOrDefault();
            }
            await NapTruongThongSoAsync();
        }
        finally
        {
            _dangNap = false;
        }
    });

    partial void OnNhomDangChonChanged(NhomLinhKien? value)
    {
        if (!_dangNap) _ = ChayAsync(NapTruongThongSoAsync);
    }

    private async Task NapTruongThongSoAsync()
    {
        Truongs.Clear();
        if (NhomDangChon is not null)
        {
            foreach (var t in await danhMucService.LayTruongThongSoAsync(NhomDangChon.MaNhom))
            {
                _thongSoHienTai.TryGetValue(t.Khoa, out var v);
                Truongs.Add(new TruongThongSoViewModel(t, v));
            }
        }
        OnPropertyChanged(nameof(CoThongSo));
    }

    [RelayCommand]
    private Task ChonAnhAsync() => ChayAsync(async () =>
    {
        var file = filePicker.ChonFileMo("Ảnh|*.jpg;*.jpeg;*.png;*.bmp;*.gif", "Chọn ảnh linh kiện");
        if (file is null) return;
        Anh = await imageStorage.LuuAnhAsync(file);
        AnhHienThi = imageStorage.LayDuongDanDayDu(Anh);
    });

    [RelayCommand]
    private void XoaAnh()
    {
        Anh = null;
        AnhHienThi = null;
    }

    [RelayCommand]
    private Task LuuAsync() => ChayAsync(async () =>
    {
        // Kiểm tra theo thứ tự ô trên form để báo lỗi dễ hiểu; service sẽ kiểm tra lại đầy đủ.
        if (NhomDangChon is null) throw new ValidationException("Chưa chọn nhóm linh kiện.");
        if (string.IsNullOrWhiteSpace(TenHang)) throw new ValidationException("Chưa nhập hãng sản xuất.");
        if (string.IsNullOrWhiteSpace(TenLK)) throw new ValidationException("Chưa nhập tên linh kiện.");

        var dto = new LinhKienChiTietDto
        {
            MaLK = MaLK,
            MaNhom = NhomDangChon.MaNhom,
            TenLK = TenLK,
            PartNumber = PartNumber,
            GiaBan = NhapLieu.DocTien(GiaBan, "giá bán"),
            GiaNhap = NhapLieu.DocTien(GiaNhap, "giá nhập"),
            BaoHanhThang = NhapLieu.DocSoNguyen(BaoHanhThang, "Bảo hành"),
            SoLuongTon = NhapLieu.DocSoNguyen(SoLuongTon, "Số lượng tồn"),
            ThongSoKhac = ThongSoKhac,
            DaAn = DaAn,
            PhienBan = _phienBan,
            Anh = Anh,
            ThongSo = Truongs.ToDictionary(t => t.Truong.Khoa, t => t.LayGiaTri()),
        };

        dto.MaHang = (await danhMucService.LayHoacThemHangAsync(TenHang)).MaHang;

        string maLK;
        if (LaThemMoi)
        {
            maLK = await linhKienService.ThemAsync(dto);
        }
        else
        {
            await linhKienService.SuaAsync(dto);
            maLK = MaLK;
        }
        await navigation.NavigateToAsync<LinhKienDetailViewModel>(maLK);
    });

    [RelayCommand]
    private Task HuyAsync()
        => LaThemMoi
            ? navigation.NavigateToAsync<LinhKienListViewModel>()
            : navigation.NavigateToAsync<LinhKienDetailViewModel>(MaLK);
}
