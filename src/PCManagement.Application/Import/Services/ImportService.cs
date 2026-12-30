using System.Text.Json;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Services;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Import.Abstractions;
using PCManagement.Application.Import.Models;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Import;

namespace PCManagement.Application.Import.Services;

/// <summary>
/// Nghiệp vụ nhập bảng giá nhà phân phối (IMP). Đọc → ánh xạ cột → ghép trùng → xem trước → ghi.
/// Nguyên tắc: không bao giờ ghi CSDL trước khi người dùng xác nhận ở bước 5.
/// </summary>
public class ImportService(
    IEnumerable<IFileReader> readers,
    IImportRepository repo,
    IDanhMucService danhMuc,
    INguoiDungHienTai nguoiDung) : IImportService
{
    /// <summary>Từ khóa (đã bỏ dấu) để đoán cột. Trường đứng trước được ưu tiên giữ cột.</summary>
    private static readonly (string Truong, string[] TuKhoa)[] TuKhoaCot =
    [
        (AnhXaCot.GiaBan, ["gia ban", "gia le", "gia niem yet", "gia khach", "retail"]),
        (AnhXaCot.GiaNhap, ["gia nhap", "gia dai ly", "gia npp", "gia si", "don gia", "dealer", "price", "gia"]),
        (AnhXaCot.MaLK, ["ma lk", "ma linh kien", "ma noi bo"]),
        (AnhXaCot.PartNumber, ["part number", "partnumber", "part no", "p n", "pn", "ma nsx", "ma hang", "sku", "model", "ma sp"]),
        (AnhXaCot.TenLK, ["ten san pham", "ten hang", "ten linh kien", "ten sp", "san pham", "mo ta", "description", "product", "ten"]),
        (AnhXaCot.MaNhom, ["danh muc", "nhom", "loai", "category", "chung loai"]),
        (AnhXaCot.Hang, ["thuong hieu", "hang sx", "hang san xuat", "nha san xuat", "brand", "hang"]),
        (AnhXaCot.BaoHanh, ["bao hanh", "warranty", "bh"]),
    ];

    /// <summary>Từ đồng nghĩa (đã bỏ dấu) để nhận ra nhóm linh kiện từ cột "Danh mục" của NPP.</summary>
    private static readonly (string MaNhom, string[] TuKhoa)[] TuKhoaNhom =
    [
        ("CPU", ["cpu", "bo xu ly", "vi xu ly", "processor"]),
        ("MAIN", ["mainboard", "bo mach chu", "motherboard", "main"]),
        ("RAM", ["ram", "bo nho trong", "memory"]),
        ("VGA", ["vga", "card do hoa", "card man hinh", "gpu", "graphics card"]),
        ("OCUNG", ["o cung", "ssd", "hdd", "luu tru", "storage"]),
        ("PSU", ["nguon may tinh", "nguon", "psu", "power supply"]),
        ("CASE", ["vo may tinh", "vo case", "thung may", "case"]),
        ("TANNHIET", ["tan nhiet", "cooler", "tan khi", "tan nuoc", "aio"]),
        ("MANHINH", ["man hinh", "monitor"]),
        ("PHUKIEN", ["phu kien", "ban phim", "chuot", "tai nghe", "quat", "keyboard", "mouse", "accessory"]),
    ];

    public Task<IReadOnlyList<NhaPhanPhoi>> LayNhaPhanPhoiAsync(CancellationToken ct = default)
        => repo.LayNhaPhanPhoiAsync(ct);

    public Task<NhaPhanPhoi> ThemNhaPhanPhoiAsync(string tenNPP, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(tenNPP)) throw new ValidationException("Chưa nhập tên nhà phân phối.");
        if (tenNPP.Trim().Length > 100) throw new ValidationException("Tên nhà phân phối tối đa 100 ký tự.");
        return repo.ThemNhaPhanPhoiAsync(tenNPP.Trim(), ct);
    }

    public async Task<BangDuLieuTho> DocFileAsync(string duongDan, CancellationToken ct = default)
    {
        var duoi = Path.GetExtension(duongDan).ToLowerInvariant();
        var reader = readers.FirstOrDefault(r => r.HoTro(duoi))
                     ?? throw new ValidationException("Chỉ hỗ trợ file Excel (.xlsx, .xls) và CSV (.csv).");
        if (!File.Exists(duongDan)) throw new ValidationException("Không tìm thấy file đã chọn.");

        var bang = await reader.DocAsync(duongDan, ct).ConfigureAwait(false);
        if (bang.TieuDeCot.Count < 2 || bang.Dong.Count == 0)
            throw new ValidationException("File không có bảng dữ liệu (cần ít nhất 1 dòng tiêu đề có 2 cột và 1 dòng dữ liệu).");
        return bang;
    }

    public async Task<AnhXaCot> GoiYAnhXaAsync(BangDuLieuTho bang, string maNPP, CancellationToken ct = default)
    {
        // 1. Mẫu đã lưu của NPP – dùng nếu mọi cột trong mẫu đều có trong file
        var json = await repo.LayMauAnhXaAsync(maNPP, ct).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                var mau = JsonSerializer.Deserialize<AnhXaCot>(json);
                if (mau is not null && mau.TruongSangCot.Values.All(c => bang.TieuDeCot.Contains(c)))
                    return mau;
            }
            catch (JsonException)
            {
                // Mẫu hỏng → bỏ qua, đoán lại.
            }
        }

        // 2. Đoán theo tên cột: khớp đúng cụm từ trước, sau đó mới tới "chứa"
        var anhXa = new AnhXaCot();
        var cotDaDung = new HashSet<string>();
        foreach (var (truong, tuKhoa) in TuKhoaCot)
        {
            var cot = TimCot(bang.TieuDeCot, tuKhoa, cotDaDung, chinhXac: true)
                      ?? TimCot(bang.TieuDeCot, tuKhoa, cotDaDung, chinhXac: false);
            if (cot is null) continue;
            anhXa.TruongSangCot[truong] = cot;
            cotDaDung.Add(cot);
        }
        return anhXa;
    }

    private static string? TimCot(IReadOnlyList<string> tieuDe, string[] tuKhoa, HashSet<string> daDung, bool chinhXac)
    {
        foreach (var tk in tuKhoa)
        {
            foreach (var cot in tieuDe)
            {
                if (daDung.Contains(cot)) continue;
                var c = ChuanHoa.Chu(cot);
                if (chinhXac ? c == tk : (" " + c + " ").Contains(" " + tk + " ")) return cot;
            }
        }
        return null;
    }

    public async Task<IReadOnlyList<DongXemTruoc>> XemTruocAsync(BangDuLieuTho bang, AnhXaCot anhXa,
        IProgress<int>? tienDo = null, CancellationToken ct = default)
    {
        if (anhXa.LayCot(AnhXaCot.TenLK) is null) throw new ValidationException("Chưa chọn cột \"Tên linh kiện\".");
        if (anhXa.LayCot(AnhXaCot.GiaNhap) is null) throw new ValidationException("Chưa chọn cột \"Giá nhập\".");
        if (anhXa.TyLeLai is < 0 or > 500) throw new ValidationException("Tỷ lệ lãi phải từ 0 đến 500%.");

        var coSan = await repo.LayLinhKienDeGhepAsync(ct).ConfigureAwait(false);
        var nhoms = await danhMuc.LayNhomAsync(ct).ConfigureAwait(false);
        var hangs = await danhMuc.LayHangAsync(ct).ConfigureAwait(false);

        // Phần xử lý từng dòng tốn CPU với file lớn → chạy nền để giao diện không đơ
        return await Task.Run(() => XuLy(bang, anhXa, coSan, nhoms, hangs, tienDo, ct), ct).ConfigureAwait(false);
    }

    private static List<DongXemTruoc> XuLy(BangDuLieuTho bang, AnhXaCot anhXa, IReadOnlyList<LinhKienDeGhep> coSan,
        IReadOnlyList<NhomLinhKien> nhoms, IReadOnlyList<Hang> hangs, IProgress<int>? tienDo, CancellationToken ct)
    {
        var theoPart = coSan.Where(l => !string.IsNullOrWhiteSpace(l.PartNumber))
            .GroupBy(l => ChuanHoa.Chu(l.PartNumber)).ToDictionary(g => g.Key, g => g.First());
        var theoMa = coSan.ToDictionary(l => l.MaLK.ToUpperInvariant());
        var theoTen = coSan.GroupBy(l => ChuanHoa.Chu(l.TenLK)).ToDictionary(g => g.Key, g => g.First());
        var tenNhom = nhoms.ToDictionary(n => n.MaNhom, n => n.TenNhom);
        // Hãng sắp theo độ dài tên giảm dần để "Cooler Master" thắng "Cooler"
        var hangTheoTen = hangs.Select(h => (Khoa: ChuanHoa.Chu(h.TenHang), Hang: h))
            .Concat(hangs.Select(h => (Khoa: ChuanHoa.Chu(h.MaHang), Hang: h)))
            .Where(x => x.Khoa.Length > 0).OrderByDescending(x => x.Khoa.Length)
            .Select(x => (x.Khoa, Cum: $" {x.Khoa} ", x.Hang)).ToList();
        var nhomTheoChu = new Dictionary<string, string?>();   // cột Danh mục chỉ có vài giá trị lặp lại ở mọi dòng

        int Cot(string truong) => anhXa.LayCot(truong) is { } c ? IndexOf(bang.TieuDeCot, c) : -1;
        var cTen = Cot(AnhXaCot.TenLK);
        var cGiaNhap = Cot(AnhXaCot.GiaNhap);
        var cGiaBan = Cot(AnhXaCot.GiaBan);
        var cPart = Cot(AnhXaCot.PartNumber);
        var cMa = Cot(AnhXaCot.MaLK);
        var cNhom = Cot(AnhXaCot.MaNhom);
        var cHang = Cot(AnhXaCot.Hang);
        var cBaoHanh = Cot(AnhXaCot.BaoHanh);

        var ketQua = new List<DongXemTruoc>(bang.Dong.Count);
        var khoaDaGap = new Dictionary<string, int>();   // khóa ghép → số dòng gặp đầu tiên

        for (var i = 0; i < bang.Dong.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            if (i % 50 == 0) tienDo?.Report(i * 100 / bang.Dong.Count);
            var dong = bang.Dong[i];
            var soDong = i < bang.SoDongGoc.Count ? bang.SoDongGoc[i] : i + 1;
            string? O(int cot) => cot >= 0 && cot < dong.Count ? dong[cot]?.Trim() : null;

            var ten = O(cTen) ?? "";
            var part = O(cPart);
            var giaNhapText = O(cGiaNhap);

            DongXemTruoc Loi(string lyDo) => new()
            {
                SoDong = soDong, Loai = LoaiThayDoi.Loi, TenLK = ten, PartNumber = part, LyDoLoi = lyDo,
            };

            if (string.IsNullOrWhiteSpace(ten)) { ketQua.Add(Loi("Thiếu tên linh kiện.")); continue; }
            if (ten.Length > 200) { ketQua.Add(Loi("Tên dài quá 200 ký tự.")); continue; }

            var giaNhap = ChuanHoa.Gia(giaNhapText);
            if (giaNhap is null) { ketQua.Add(Loi($"Giá nhập không hợp lệ: \"{giaNhapText}\".")); continue; }

            decimal? giaBanFile = null;
            if (cGiaBan >= 0)
            {
                var t = O(cGiaBan);
                if (!string.IsNullOrWhiteSpace(t))
                {
                    giaBanFile = ChuanHoa.Gia(t);
                    if (giaBanFile is null) { ketQua.Add(Loi($"Giá bán không hợp lệ: \"{t}\".")); continue; }
                }
            }

            // ---- Ghép trùng: PartNumber → Mã → Tên ----
            LinhKienDeGhep? khop = null;
            string? cachKhop = null;
            var tenChuan = ChuanHoa.Chu(ten);
            var partChuan = ChuanHoa.Chu(part);
            if (!string.IsNullOrWhiteSpace(part) && theoPart.TryGetValue(partChuan, out var k1)) { khop = k1; cachKhop = "PartNumber"; }
            else if (O(cMa) is { Length: > 0 } ma && theoMa.TryGetValue(ma.ToUpperInvariant(), out var k2)) { khop = k2; cachKhop = "Mã"; }
            else if (theoTen.TryGetValue(tenChuan, out var k3)) { khop = k3; cachKhop = "Tên"; }

            // Trùng trong chính file: dòng sau bị báo lỗi
            var khoa = khop?.MaLK ?? (string.IsNullOrWhiteSpace(part) ? "TEN:" + tenChuan : "PN:" + partChuan);
            if (khoaDaGap.TryGetValue(khoa, out var dongTruoc)) { ketQua.Add(Loi($"Trùng với dòng {dongTruoc} trong file.")); continue; }
            khoaDaGap[khoa] = soDong;

            if (khop is not null)
            {
                var giaBanMoi = giaBanFile
                                ?? (anhXa.CapNhatGiaBan ? ChuanHoa.LamTronGia(giaNhap.Value * (1 + anhXa.TyLeLai / 100m)) : null);
                var doi = giaNhap != khop.GiaNhap || (giaBanMoi is not null && giaBanMoi != khop.GiaBan);
                ketQua.Add(new DongXemTruoc
                {
                    SoDong = soDong, Loai = doi ? LoaiThayDoi.DoiGia : LoaiThayDoi.KhongDoi, DuocChon = doi,
                    MaLKKhop = khop.MaLK, CachKhop = cachKhop, TenLK = khop.TenLK, PartNumber = part,
                    MaNhom = khop.MaNhom, TenNhom = tenNhom.GetValueOrDefault(khop.MaNhom),
                    GiaNhapCu = khop.GiaNhap, GiaNhapMoi = giaNhap, GiaBanCu = khop.GiaBan, GiaBanMoi = giaBanMoi,
                });
                continue;
            }

            // ---- Linh kiện mới: cần nhóm và hãng ----
            var chuNhom = O(cNhom) ?? "";
            if (!nhomTheoChu.TryGetValue(chuNhom, out var maNhom)) nhomTheoChu[chuNhom] = maNhom = NhanDangNhom(chuNhom, nhoms);
            maNhom ??= anhXa.MaNhomMacDinh;
            if (maNhom is null) { ketQua.Add(Loi("Không xác định được nhóm (chọn \"Nhóm mặc định\" ở bước 2).")); continue; }

            string? maHang = null, tenHang = null;
            var hangMoi = false;
            var hangText = O(cHang);
            if (!string.IsNullOrWhiteSpace(hangText))
            {
                var hangChuan = ChuanHoa.Chu(hangText);
                var h = hangTheoTen.Find(x => x.Khoa == hangChuan).Hang;
                if (h is not null) { maHang = h.MaHang; tenHang = h.TenHang; }
                else if (ChuanHoa.MaHang(hangText).Length > 0) { maHang = ChuanHoa.MaHang(hangText); tenHang = hangText; hangMoi = true; }
            }
            else
            {
                // Không có cột hãng: tìm tên hãng nằm trong tên sản phẩm
                var cumTen = $" {tenChuan} ";
                var h = hangTheoTen.Find(x => cumTen.Contains(x.Cum)).Hang;
                if (h is not null) { maHang = h.MaHang; tenHang = h.TenHang; }
            }
            if (maHang is null) { ketQua.Add(Loi("Không xác định được hãng (thêm cột Hãng hoặc ghi hãng trong tên).")); continue; }

            ketQua.Add(new DongXemTruoc
            {
                SoDong = soDong, Loai = LoaiThayDoi.Moi, DuocChon = false,
                TenLK = ten, PartNumber = part, MaNhom = maNhom, TenNhom = tenNhom.GetValueOrDefault(maNhom),
                MaHang = maHang, TenHang = tenHang, HangMoi = hangMoi,
                GiaNhapMoi = giaNhap,
                GiaBanMoi = giaBanFile ?? ChuanHoa.LamTronGia(giaNhap.Value * (1 + anhXa.TyLeLai / 100m)),
                BaoHanhThang = ChuanHoa.BaoHanh(O(cBaoHanh)),
            });
        }

        tienDo?.Report(100);
        return ketQua;
    }

    private static int IndexOf(IReadOnlyList<string> ds, string giaTri)
    {
        for (var i = 0; i < ds.Count; i++) if (ds[i] == giaTri) return i;
        return -1;
    }

    /// <summary>"Card màn hình" → VGA, "Ổ cứng SSD" → OCUNG. Thử khớp mã/tên nhóm trước, rồi tới từ đồng nghĩa dài nhất.</summary>
    internal static string? NhanDangNhom(string? text, IReadOnlyList<NhomLinhKien> nhoms)
    {
        var t = ChuanHoa.Chu(text);
        if (t.Length == 0) return null;

        var trucTiep = nhoms.FirstOrDefault(n => ChuanHoa.Chu(n.MaNhom) == t || ChuanHoa.Chu(n.TenNhom) == t);
        if (trucTiep is not null) return trucTiep.MaNhom;

        var cum = " " + t + " ";
        return TuKhoaNhom
            .SelectMany(x => x.TuKhoa.Select(tk => (x.MaNhom, TuKhoa: tk)))
            .OrderByDescending(x => x.TuKhoa.Length)
            .FirstOrDefault(x => cum.Contains(" " + x.TuKhoa + " ")).MaNhom;
    }

    public async Task<KetQuaNhap> GhiVaoCsdlAsync(IReadOnlyList<DongXemTruoc> dongXemTruoc, AnhXaCot anhXa, string maNPP,
        string tenFile, CancellationToken ct = default)
    {
        var chon = dongXemTruoc.Where(d => d.DuocChon && d.CoTheGhi).ToList();
        if (chon.Count == 0) throw new ValidationException("Chưa chọn dòng nào để ghi.");

        var capNhat = chon.Where(d => d.Loai == LoaiThayDoi.DoiGia)
            .Select(d => new CapNhatGiaNhap(d.MaLKKhop!, d.GiaNhapMoi!.Value, d.GiaBanMoi))
            .ToList();

        var hangMoi = chon.Where(d => d.Loai == LoaiThayDoi.Moi && d.HangMoi)
            .GroupBy(d => d.MaHang!)
            .Select(g => new Hang { MaHang = g.Key, TenHang = g.First().TenHang!.Trim() })
            .ToList();

        var nhoms = await danhMuc.LayNhomAsync(ct).ConfigureAwait(false);
        var linhKienMoi = chon.Where(d => d.Loai == LoaiThayDoi.Moi).Select(d =>
        {
            var canThongSo = nhoms.FirstOrDefault(n => n.MaNhom == d.MaNhom)?.CoKiemTraTuongThich ?? true;
            var lk = ThongSoMapper.TaoRong(d.MaNhom!);
            lk.MaNhom = d.MaNhom!;
            lk.MaHang = d.MaHang!;
            lk.TenLK = d.TenLK;
            lk.PartNumber = string.IsNullOrWhiteSpace(d.PartNumber) ? null : d.PartNumber;
            lk.GiaNhap = d.GiaNhapMoi!.Value;
            lk.GiaBan = d.GiaBanMoi!.Value;
            lk.BaoHanhThang = d.BaoHanhThang ?? 0;
            lk.SoLuongTon = 0;
            // Nhóm cần kiểm tra tương thích: ẩn cho tới khi bổ sung thông số kỹ thuật
            lk.DaAn = canThongSo;
            lk.ThongSoKhac = canThongSo ? $"Nhập từ file \"{tenFile}\" – cần bổ sung thông số kỹ thuật rồi bỏ ẩn." : null;
            lk.NgayTao = lk.NgayCapNhatGia = DateTime.Now;
            return lk;
        }).ToList();

        // PartNumber mới không được trùng nhau
        var partTrung = linhKienMoi.Where(l => l.PartNumber is not null).GroupBy(l => l.PartNumber!.ToUpperInvariant())
            .FirstOrDefault(g => g.Count() > 1);
        if (partTrung is not null) throw new ValidationException($"PartNumber \"{partTrung.Key}\" xuất hiện nhiều lần trong các dòng mới.");

        return await repo.GhiAsync(new GoiGhiNhap
        {
            MaNPP = maNPP,
            MaND = nguoiDung.MaND,
            TenFile = tenFile,
            SoDongLoi = dongXemTruoc.Count(d => d.Loai == LoaiThayDoi.Loi),
            MauAnhXaJson = JsonSerializer.Serialize(anhXa),
            CapNhatGia = capNhat,
            LinhKienMoi = linhKienMoi,
            HangMoi = hangMoi,
        }, ct).ConfigureAwait(false);
    }
}
