using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Catalog.ViewModels;

/// <summary>Một lựa chọn trong combobox lọc (null = "Tất cả").</summary>
public record LuaChonLoc<T>(string Ten, T? GiaTri);

/// <summary>Tham số mở form thêm mới (kèm nhóm đang chọn để chọn sẵn).</summary>
public record ThemLinhKienMoi(string? MaNhom);

/// <summary>
/// Màn Danh mục: cây nhóm, lưới thẻ / bảng, bộ lọc. Đăng ký Singleton để khi quay lại
/// từ màn chi tiết vẫn giữ nhóm, từ khóa và bộ lọc đang chọn.
/// </summary>
public partial class LinhKienListViewModel(
    ILinhKienService linhKienService,
    IDanhMucService danhMucService,
    INavigationService navigation,
    IDialogService dialog,
    IBaoCaoTonKhoService baoCaoTonKho,
    IDuLieuCoSanService duLieuCoSan,
    IFilePickerService filePicker) : BaseViewModel, INavigationAware
{
    private static readonly string[] NhomCoSocket = ["", MaNhomLinhKien.CPU, MaNhomLinhKien.Mainboard, MaNhomLinhKien.TanNhiet];

    private bool _daNapDanhMuc;
    private bool _tamDungTaiLai;
    private int _lanTai;
    private CancellationTokenSource? _ctsGoPhim;

    public ObservableCollection<NhomLinhKien> Nhoms { get; } = [];
    public ObservableCollection<LuaChonLoc<string>> Hangs { get; } = [];
    public ObservableCollection<LuaChonLoc<string>> Sockets { get; } = [];
    public ObservableCollection<LuaChonLoc<int?>> DungLuongs { get; } = [];

    /// <summary>Thay cả danh sách một lần để giao diện chỉ vẽ lại một lần.</summary>
    [ObservableProperty] private IReadOnlyList<LinhKienDto> _linhKiens = [];
    [ObservableProperty] private NhomLinhKien? _nhomDangChon;
    [ObservableProperty] private LuaChonLoc<string>? _hangDangChon;
    [ObservableProperty] private LuaChonLoc<string>? _socketDangChon;
    [ObservableProperty] private LuaChonLoc<int?>? _dungLuongDangChon;
    [ObservableProperty] private string _tuKhoa = "";
    [ObservableProperty] private string _giaTu = "";
    [ObservableProperty] private string _giaDen = "";
    [ObservableProperty] private bool _chiConHang;
    [ObservableProperty] private bool _hienDaAn;
    [ObservableProperty] private string _thongKe = "";
    /// <summary>Hiện giữa màn hình khi không có linh kiện nào.</summary>
    [ObservableProperty] private string _thongBaoTrong = "";
    /// <summary>Số linh kiện nạp nhanh được từ file PCManagement.DuLieu.dll. Lớn hơn 0 thì màn trống có thêm nút nạp.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NapNhanhDuoc), nameof(ChuNutNapNhanh))]
    private int _soNapNhanh;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TenCheDoKhac))]
    private bool _cheDoThe = true;

    public bool NapNhanhDuoc => SoNapNhanh > 0;
    public string ChuNutNapNhanh => $"Nạp nhanh {SoNapNhanh} linh kiện có sẵn";
    public string TenCheDoKhac => CheDoThe ? "Dạng bảng" : "Dạng thẻ";
    public bool HienLocSocket => NhomCoSocket.Contains(NhomDangChon?.MaNhom ?? "");
    public bool HienLocDungLuong => NhomDangChon?.MaNhom is MaNhomLinhKien.RAM or MaNhomLinhKien.OCung;

    public async Task OnNavigatedToAsync(object? thamSo)
    {
        await ChayAsync(_daNapDanhMuc ? NapHangMoiAsync : NapDanhMucAsync);
        await TaiLaiAsync();
    }

    private async Task NapDanhMucAsync()
    {
        _tamDungTaiLai = true;
        try
        {
            Nhoms.Clear();
            Nhoms.Add(new NhomLinhKien { MaNhom = "", TenNhom = "Tất cả linh kiện" });
            foreach (var n in await danhMucService.LayNhomAsync()) Nhoms.Add(n);

            Hangs.Clear();
            foreach (var h in await LayHangDeLocAsync()) Hangs.Add(h);

            Sockets.Clear();
            Sockets.Add(new("Tất cả socket", null));
            foreach (var s in await danhMucService.LaySocketAsync()) Sockets.Add(new(s.TenSocket, s.MaSocket));

            NhomDangChon = Nhoms[0];
            HangDangChon = Hangs[0];
            SocketDangChon = Sockets[0];
            CapNhatLuaChonDungLuong();
            _daNapDanhMuc = true;
        }
        finally
        {
            _tamDungTaiLai = false;
        }
    }

    private async Task<List<LuaChonLoc<string>>> LayHangDeLocAsync()
        => [new("Tất cả hãng", null), .. (await danhMucService.LayHangAsync()).Select(h => new LuaChonLoc<string>(h.TenHang, h.MaHang))];

    /// <summary>Thêm linh kiện hoặc nhập file có thể thêm hãng mới: nạp lại ô lọc hãng, giữ hãng đang chọn.</summary>
    private async Task NapHangMoiAsync()
    {
        var moi = await LayHangDeLocAsync();
        if (moi.SequenceEqual(Hangs)) return;
        var dangChon = HangDangChon;
        _tamDungTaiLai = true;
        Hangs.Clear();
        foreach (var h in moi) Hangs.Add(h);
        HangDangChon = Hangs.FirstOrDefault(h => h == dangChon) ?? Hangs[0];
        _tamDungTaiLai = false;
    }

    // ===== Thay đổi bộ lọc → tải lại =====
    partial void OnNhomDangChonChanged(NhomLinhKien? value)
    {
        OnPropertyChanged(nameof(HienLocSocket));
        OnPropertyChanged(nameof(HienLocDungLuong));
        var tam = _tamDungTaiLai;
        _tamDungTaiLai = true;
        if (!HienLocSocket) SocketDangChon = Sockets.FirstOrDefault();
        CapNhatLuaChonDungLuong();
        _tamDungTaiLai = tam;
        _ = TaiLaiNeuDuocAsync();
    }

    partial void OnHangDangChonChanged(LuaChonLoc<string>? value) => _ = TaiLaiNeuDuocAsync();
    partial void OnSocketDangChonChanged(LuaChonLoc<string>? value) => _ = TaiLaiNeuDuocAsync();
    partial void OnDungLuongDangChonChanged(LuaChonLoc<int?>? value) => _ = TaiLaiNeuDuocAsync();
    partial void OnChiConHangChanged(bool value) => _ = TaiLaiNeuDuocAsync();
    partial void OnHienDaAnChanged(bool value) => _ = TaiLaiNeuDuocAsync();
    partial void OnTuKhoaChanged(string value) => _ = TaiLaiSauKhiGoAsync();
    partial void OnGiaTuChanged(string value) => _ = TaiLaiSauKhiGoAsync();
    partial void OnGiaDenChanged(string value) => _ = TaiLaiSauKhiGoAsync();

    private void CapNhatLuaChonDungLuong()
    {
        int[] mucs = NhomDangChon?.MaNhom switch
        {
            MaNhomLinhKien.RAM => [8, 16, 32, 64, 96],
            MaNhomLinhKien.OCung => [480, 500, 512, 1000, 2000],
            _ => [],
        };
        DungLuongs.Clear();
        DungLuongs.Add(new("Tất cả dung lượng", null));
        foreach (var gb in mucs) DungLuongs.Add(new(gb >= 1000 ? $"{gb / 1000} TB" : $"{gb} GB", gb));
        DungLuongDangChon = DungLuongs[0];
    }

    private Task TaiLaiNeuDuocAsync() => _tamDungTaiLai || !_daNapDanhMuc ? Task.CompletedTask : TaiLaiAsync();

    /// <summary>Chờ người dùng gõ xong 300ms rồi mới tìm, tránh truy vấn mỗi phím.</summary>
    private async Task TaiLaiSauKhiGoAsync()
    {
        _ctsGoPhim?.Cancel();
        var cts = _ctsGoPhim = new CancellationTokenSource();
        try
        {
            await Task.Delay(300, cts.Token);
            await TaiLaiNeuDuocAsync();
        }
        catch (TaskCanceledException)
        {
            // Người dùng gõ tiếp – bỏ lần tìm này.
        }
    }

    [RelayCommand]
    private Task TaiLaiAsync() => ChayAsync(async () =>
    {
        var lan = ++_lanTai;
        var ketQua = await linhKienService.TimKiemAsync(TaoBoLoc());
        if (lan != _lanTai) return;   // đã có lần tải mới hơn

        // Quay lại màn này mà dữ liệu không đổi thì giữ nguyên, khỏi vẽ lại
        if (!ketQua.SequenceEqual(LinhKiens)) LinhKiens = ketQua;
        ThongKe = $"{ketQua.Count} linh kiện";
        SoNapNhanh = ketQua.Count == 0 && !DangLoc ? await duLieuCoSan.SoNapDuocAsync() : 0;
        if (ketQua.Count == 0) ThongBaoTrong = await LyDoTrongAsync();
    });

    [RelayCommand]
    private Task NapNhanhAsync() => ChayAsync(async () =>
    {
        // Task.Run: ghi vài trăm dòng và gần 100 file ảnh, không để treo cửa sổ
        var kq = await Task.Run(() => duLieuCoSan.NapAsync());
        await NapHangMoiAsync();
        await TaiLaiAsync();
        dialog.ThongBao($"Đã nạp {kq.SoLinhKien} linh kiện kèm thông số, ảnh, giá và lịch sử giá.\n\nGiá và số lượng tồn là số tham khảo, hãy sửa lại theo cửa hàng. " +
            "Không cần nữa thì xóa ở Cài đặt.", "Nạp nhanh dữ liệu");
    });

    private async Task<string> LyDoTrongAsync()
    {
        if (DangLoc) return "Không có linh kiện nào khớp bộ lọc.";
        return !HienDaAn && (await linhKienService.TimKiemAsync(new BoLocLinhKien { BaoGomDaAn = true })).Count is > 0 and var soAn
            ? $"Chưa có linh kiện nào đang bán. {soAn} linh kiện đang ẩn, thường là vừa nhập từ file và chờ bổ sung thông số.\nTick \"Hiện cả linh kiện đã ẩn\" ở khung Bộ lọc để xem."
            : "Danh mục đang trống.\nBấm Thêm linh kiện để nhập từng món, hoặc vào Nhập dữ liệu để đưa cả bảng giá của nhà phân phối vào.";
    }

    private bool DangLoc => TaoBoLoc() is not { TuKhoa: null or "", MaNhom: null, MaHang: null, MaSocket: null, DungLuongGB: null, GiaTu: null, GiaDen: null, ConHang: null };

    private BoLocLinhKien TaoBoLoc() => new()
    {
        TuKhoa = TuKhoa,
        MaNhom = string.IsNullOrEmpty(NhomDangChon?.MaNhom) ? null : NhomDangChon.MaNhom,
        MaHang = HangDangChon?.GiaTri,
        MaSocket = HienLocSocket ? SocketDangChon?.GiaTri : null,
        DungLuongGB = HienLocDungLuong ? DungLuongDangChon?.GiaTri : null,
        GiaTu = NhapLieu.DocTienTuyChon(GiaTu),
        GiaDen = NhapLieu.DocTienTuyChon(GiaDen),
        ConHang = ChiConHang ? true : null,
        BaoGomDaAn = HienDaAn,
    };

    // ===== Báo cáo tồn kho: lấy đúng các linh kiện đang lọc trên màn hình =====
    [RelayCommand]
    private Task XuatTonKhoPdfAsync() => XuatTonKhoAsync(".pdf", baoCaoTonKho.XuatPdfAsync);

    [RelayCommand]
    private Task XuatTonKhoExcelAsync() => XuatTonKhoAsync(".xlsx", baoCaoTonKho.XuatExcelAsync);

    private Task XuatTonKhoAsync(string duoi, Func<BoLocLinhKien, string, string, CancellationToken, Task> xuat) => ChayAsync(() =>
    {
        var boLoc = TaoBoLoc();
        var phamVi = MoTaBoLoc(boLoc);
        return XuatBaoCao.LuuAsync(filePicker, dialog, $"TonKho_{DateTime.Now:yyyy-MM-dd}", duoi, file => xuat(boLoc, phamVi, file, default));
    });

    /// <summary>Ví dụ: "CPU, hãng Intel, chỉ hàng còn trong kho".</summary>
    private string MoTaBoLoc(BoLocLinhKien b)
    {
        var y = new List<string> { b.MaNhom is null ? "tất cả linh kiện" : NhomDangChon!.TenNhom };
        if (!string.IsNullOrWhiteSpace(b.TuKhoa)) y.Add($"từ khóa \"{b.TuKhoa.Trim()}\"");
        if (b.MaHang is not null) y.Add($"hãng {HangDangChon!.Ten}");
        if (b.MaSocket is not null) y.Add($"socket {SocketDangChon!.Ten}");
        if (b.DungLuongGB is not null) y.Add($"dung lượng {DungLuongDangChon!.Ten}");
        if (b.GiaTu is { } tu) y.Add($"giá từ {NhapLieu.DinhDangTien(tu)} ₫");
        if (b.GiaDen is { } den) y.Add($"giá đến {NhapLieu.DinhDangTien(den)} ₫");
        if (b.ConHang == true) y.Add("chỉ hàng còn trong kho");
        if (b.BaoGomDaAn) y.Add("gồm cả linh kiện đã ẩn");
        return string.Join(", ", y);
    }

    [RelayCommand]
    private Task XoaLocAsync()
    {
        _tamDungTaiLai = true;
        TuKhoa = GiaTu = GiaDen = "";
        HangDangChon = Hangs.FirstOrDefault();
        SocketDangChon = Sockets.FirstOrDefault();
        DungLuongDangChon = DungLuongs.FirstOrDefault();
        ChiConHang = HienDaAn = false;
        _tamDungTaiLai = false;
        return TaiLaiAsync();
    }

    [RelayCommand]
    private void DoiCheDo() => CheDoThe = !CheDoThe;

    [RelayCommand]
    private Task ThemAsync()
        => navigation.NavigateToAsync<LinhKienEditViewModel>(
            new ThemLinhKienMoi(string.IsNullOrEmpty(NhomDangChon?.MaNhom) ? null : NhomDangChon.MaNhom));

    [RelayCommand]
    private Task XemChiTietAsync(LinhKienDto? lk)
        => lk is null ? Task.CompletedTask : navigation.NavigateToAsync<LinhKienDetailViewModel>(lk.MaLK);

    [RelayCommand]
    private Task SuaAsync(LinhKienDto? lk)
        => lk is null ? Task.CompletedTask : navigation.NavigateToAsync<LinhKienEditViewModel>(lk.MaLK);

    [RelayCommand]
    private Task NhanBanAsync(LinhKienDto? lk) => ChayAsync(async () =>
    {
        if (lk is null) return;
        var maMoi = await linhKienService.NhanBanAsync(lk.MaLK);
        await navigation.NavigateToAsync<LinhKienEditViewModel>(maMoi);
    });

    [RelayCommand]
    private Task AnHienAsync(LinhKienDto? lk) => ChayAsync(async () =>
    {
        if (lk is null) return;
        if (!lk.DaAn && !dialog.XacNhan(
                $"Ẩn \"{lk.TenLK}\"?\n\nLinh kiện bị ẩn sẽ không xuất hiện khi tư vấn cấu hình. Có thể hiện lại sau.",
                "Ẩn linh kiện"))
        {
            return;
        }
        await linhKienService.AnAsync(lk.MaLK, !lk.DaAn);
        await TaiLaiAsync();
    });
}
