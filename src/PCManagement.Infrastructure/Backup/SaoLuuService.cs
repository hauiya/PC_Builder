using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Import;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Entities.Recommendation;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Infrastructure.Backup;

/// <summary>
/// Sao lưu / khôi phục do ứng dụng tự làm: 1 file .zip = dulieu.json (toàn bộ bảng) + thongtin.json + Images/.
/// Lý do không dùng BACKUP DATABASE: tài khoản dịch vụ SQL Server (NT Service\MSSQLSERVER) không ghi được vào
/// thư mục của người dùng (lỗi hệ điều hành 5), và ứng dụng cũng không đọc được thư mục Backup của SQL Server.
/// </summary>
public class SaoLuuService(IDbContextFactory<AppDbContext> factory, IImageStorage anh, string? thuMucTuDong = null) : IBackupService
{
    private const int PhienBanDinhDang = 1;

    /// <summary>Mặc định %AppData%\PCManagement\SaoLuuTuDong (test truyền thư mục tạm).</summary>
    public string ThuMucTuDong { get; } = thuMucTuDong
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PCManagement", "SaoLuuTuDong");

    /// <summary>Toàn bộ dữ liệu – mỗi bảng 1 mảng. LinhKien đa hình (CPU, VGA…) có trường "$loai".</summary>
    public class GoiDuLieu
    {
        public List<NhomLinhKien> NhomLinhKien { get; set; } = [];
        public List<Hang> Hang { get; set; } = [];
        public List<Socket> Socket { get; set; } = [];
        public List<LinhKien> LinhKien { get; set; } = [];
        public List<TanNhietSocket> TanNhietSocket { get; set; } = [];
        public List<ChipsetDoiCPU> ChipsetDoiCPU { get; set; } = [];
        public List<NguoiDung> NguoiDung { get; set; } = [];
        public List<CaiDat> CaiDat { get; set; } = [];
        public List<HoSoNhuCau> HoSoNhuCau { get; set; } = [];
        public List<PhanBoNganSach> PhanBoNganSach { get; set; } = [];
        public List<PhanMem> PhanMem { get; set; } = [];
        public List<KhachHang> KhachHang { get; set; } = [];
        public List<BaoGia> BaoGia { get; set; } = [];
        public List<ChiTietBaoGia> ChiTietBaoGia { get; set; } = [];
        public List<NhaPhanPhoi> NhaPhanPhoi { get; set; } = [];
        public List<LanNhapFile> LanNhapFile { get; set; } = [];
        public List<LichSuGia> LichSuGia { get; set; } = [];

        public int TongBanGhi => NhomLinhKien.Count + Hang.Count + Socket.Count + LinhKien.Count + TanNhietSocket.Count
            + ChipsetDoiCPU.Count + NguoiDung.Count + CaiDat.Count + HoSoNhuCau.Count + PhanBoNganSach.Count + PhanMem.Count
            + KhachHang.Count + BaoGia.Count + ChiTietBaoGia.Count + NhaPhanPhoi.Count + LanNhapFile.Count + LichSuGia.Count;
    }

    public record ThongTinSaoLuu(int PhienBan, string? Migration, DateTime ThoiGian, int SoBanGhi, int SoAnh);

    /// <summary>JSON chỉ chứa cột dữ liệu (bỏ thuộc tính điều hướng, thuộc tính tính toán) + đa hình LinhKien.</summary>
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = false,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                ti =>
                {
                    if (ti.Kind != JsonTypeInfoKind.Object || ti.Type.Namespace?.StartsWith("PCManagement.Domain.Entities") != true) return;
                    foreach (var p in ti.Properties.Where(p => p.Set is null || !LaCotDuLieu(p.PropertyType)).ToList())
                        ti.Properties.Remove(p);
                    if (ti.Type == typeof(LinhKien))
                    {
                        ti.PolymorphismOptions = new JsonPolymorphismOptions
                        {
                            TypeDiscriminatorPropertyName = "$loai",
                            DerivedTypes =
                            {
                                new(typeof(CPU), "CPU"), new(typeof(Mainboard), "MAIN"), new(typeof(RAM), "RAM"),
                                new(typeof(VGA), "VGA"), new(typeof(OCung), "OCUNG"), new(typeof(PSU), "PSU"),
                                new(typeof(CaseMayTinh), "CASE"), new(typeof(TanNhiet), "TANNHIET"),
                            },
                        };
                    }
                },
            },
        },
    };

    private static bool LaCotDuLieu(Type t)
    {
        t = Nullable.GetUnderlyingType(t) ?? t;
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) || t == typeof(DateTime);
    }

    // ============================== SAO LƯU ==============================

    public async Task<KetQuaSaoLuu> SaoLuuAsync(string thuMucDich, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(thuMucDich)) throw new ValidationException("Chưa chọn thư mục sao lưu.");
        var ketQua = await GhiFileAsync(thuMucDich, ct).ConfigureAwait(false);
        await GhiThoiDiemSaoLuuAsync(ct).ConfigureAwait(false);
        return ketQua;
    }

    private async Task<KetQuaSaoLuu> GhiFileAsync(string thuMucDich, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var goi = new GoiDuLieu
        {
            NhomLinhKien = await db.NhomLinhKiens.AsNoTracking().ToListAsync(ct),
            Hang = await db.Hangs.AsNoTracking().ToListAsync(ct),
            Socket = await db.Sockets.AsNoTracking().ToListAsync(ct),
            LinhKien = await db.LinhKiens.AsNoTracking().ToListAsync(ct),
            TanNhietSocket = await db.TanNhietSockets.AsNoTracking().ToListAsync(ct),
            ChipsetDoiCPU = await db.ChipsetDoiCPUs.AsNoTracking().ToListAsync(ct),
            NguoiDung = await db.NguoiDungs.AsNoTracking().ToListAsync(ct),
            CaiDat = await db.CaiDats.AsNoTracking().ToListAsync(ct),
            HoSoNhuCau = await db.HoSoNhuCaus.AsNoTracking().ToListAsync(ct),
            PhanBoNganSach = await db.PhanBoNganSachs.AsNoTracking().ToListAsync(ct),
            PhanMem = await db.PhanMems.AsNoTracking().ToListAsync(ct),
            KhachHang = await db.KhachHangs.AsNoTracking().ToListAsync(ct),
            BaoGia = await db.BaoGias.AsNoTracking().ToListAsync(ct),
            ChiTietBaoGia = await db.ChiTietBaoGias.AsNoTracking().ToListAsync(ct),
            NhaPhanPhoi = await db.NhaPhanPhois.AsNoTracking().ToListAsync(ct),
            LanNhapFile = await db.LanNhapFiles.AsNoTracking().ToListAsync(ct),
            LichSuGia = await db.LichSuGias.AsNoTracking().ToListAsync(ct),
        };
        var anhs = Directory.Exists(anh.ThuMucAnh) ? Directory.GetFiles(anh.ThuMucAnh) : [];
        var thongTin = new ThongTinSaoLuu(PhienBanDinhDang, MigrationHienTai(db), DateTime.Now, goi.TongBanGhi, anhs.Length);

        var duongDan = Path.Combine(thuMucDich, $"PCManagement_SaoLuu_{DateTime.Now:yyyyMMdd_HHmmss}.zip");
        try
        {
            Directory.CreateDirectory(thuMucDich);
            await using (var fs = new FileStream(duongDan, FileMode.CreateNew, FileAccess.Write))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                await GhiMucAsync(zip, "thongtin.json", s => JsonSerializer.SerializeAsync(s, thongTin, cancellationToken: ct));
                await GhiMucAsync(zip, "dulieu.json", s => JsonSerializer.SerializeAsync(s, goi, Json, ct));
                foreach (var f in anhs) zip.CreateEntryFromFile(f, "Images/" + Path.GetFileName(f));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new BusinessException("Không ghi được file sao lưu vào thư mục đã chọn (thư mục chỉ đọc, hết dung lượng hoặc không có quyền).", ex);
        }
        return new KetQuaSaoLuu(duongDan, new FileInfo(duongDan).Length, goi.TongBanGhi, anhs.Length);
    }

    private static async Task GhiMucAsync(ZipArchive zip, string ten, Func<Stream, Task> ghi)
    {
        await using var s = zip.CreateEntry(ten, CompressionLevel.Optimal).Open();
        await ghi(s);
    }

    private static string? MigrationHienTai(AppDbContext db)
        => db.Database.IsRelational() ? db.Database.GetMigrations().LastOrDefault() : null;

    private async Task GhiThoiDiemSaoLuuAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var cd = await db.CaiDats.FirstOrDefaultAsync(c => c.Khoa == KhoaCaiDat.LanSaoLuuCuoi, ct);
        var giaTri = DateTime.Now.ToString("o", CultureInfo.InvariantCulture);
        if (cd is null) db.CaiDats.Add(new CaiDat { Khoa = KhoaCaiDat.LanSaoLuuCuoi, GiaTri = giaTri });
        else cd.GiaTri = giaTri;
        await db.SaveChangesAsync(ct);
    }

    // ============================== KHÔI PHỤC ==============================

    public async Task<KetQuaSaoLuu> KhoiPhucAsync(string fileSaoLuu, CancellationToken ct = default)
    {
        if (!File.Exists(fileSaoLuu)) throw new ValidationException("Không tìm thấy file sao lưu.");

        GoiDuLieu goi;
        ThongTinSaoLuu thongTin;
        try
        {
            using var zip = ZipFile.OpenRead(fileSaoLuu);
            thongTin = await DocMucAsync<ThongTinSaoLuu>(zip, "thongtin.json", null, ct);
            goi = await DocMucAsync<GoiDuLieu>(zip, "dulieu.json", Json, ct);
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException or KeyNotFoundException)
        {
            throw new ValidationException("File không phải bản sao lưu của PC Advisor hoặc đã bị hỏng.");
        }

        await using (var kt = await factory.CreateDbContextAsync(ct))
        {
            var hienTai = MigrationHienTai(kt);
            if (thongTin.PhienBan != PhienBanDinhDang || (hienTai is not null && thongTin.Migration != hienTai))
                throw new ValidationException(
                    $"Bản sao lưu được tạo từ phiên bản dữ liệu khác ({thongTin.Migration ?? "?"}), không khôi phục được vào phiên bản hiện tại ({hienTai}).");
        }
        if (goi.NguoiDung.Count == 0) throw new ValidationException("Bản sao lưu không có tài khoản người dùng nào – không khôi phục để tránh bị khóa ngoài.");

        // Lưới an toàn: sao lưu dữ liệu hiện tại trước khi xóa
        await GhiFileAsync(ThuMucTuDong, ct).ConfigureAwait(false);

        await using var db = await factory.CreateDbContextAsync(ct);
        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;

        // 1. Xóa theo thứ tự con → cha
        db.ChiTietBaoGias.RemoveRange(await db.ChiTietBaoGias.ToListAsync(ct));
        db.BaoGias.RemoveRange(await db.BaoGias.ToListAsync(ct));
        db.KhachHangs.RemoveRange(await db.KhachHangs.ToListAsync(ct));
        db.LichSuGias.RemoveRange(await db.LichSuGias.ToListAsync(ct));
        db.LanNhapFiles.RemoveRange(await db.LanNhapFiles.ToListAsync(ct));
        db.NhaPhanPhois.RemoveRange(await db.NhaPhanPhois.ToListAsync(ct));
        db.PhanBoNganSachs.RemoveRange(await db.PhanBoNganSachs.ToListAsync(ct));
        db.HoSoNhuCaus.RemoveRange(await db.HoSoNhuCaus.ToListAsync(ct));
        db.PhanMems.RemoveRange(await db.PhanMems.ToListAsync(ct));
        db.TanNhietSockets.RemoveRange(await db.TanNhietSockets.ToListAsync(ct));
        db.LinhKiens.RemoveRange(await db.LinhKiens.ToListAsync(ct));
        db.ChipsetDoiCPUs.RemoveRange(await db.ChipsetDoiCPUs.ToListAsync(ct));
        db.Sockets.RemoveRange(await db.Sockets.ToListAsync(ct));
        db.Hangs.RemoveRange(await db.Hangs.ToListAsync(ct));
        db.NhomLinhKiens.RemoveRange(await db.NhomLinhKiens.ToListAsync(ct));
        db.NguoiDungs.RemoveRange(await db.NguoiDungs.ToListAsync(ct));
        db.CaiDats.RemoveRange(await db.CaiDats.ToListAsync(ct));
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();

        // 2. Thêm theo thứ tự cha → con
        db.NhomLinhKiens.AddRange(goi.NhomLinhKien);
        db.Hangs.AddRange(goi.Hang);
        db.Sockets.AddRange(goi.Socket);
        db.NguoiDungs.AddRange(goi.NguoiDung);
        db.CaiDats.AddRange(goi.CaiDat);
        db.ChipsetDoiCPUs.AddRange(goi.ChipsetDoiCPU);
        db.LinhKiens.AddRange(goi.LinhKien);
        db.TanNhietSockets.AddRange(goi.TanNhietSocket);
        db.HoSoNhuCaus.AddRange(goi.HoSoNhuCau);
        db.PhanBoNganSachs.AddRange(goi.PhanBoNganSach);
        db.PhanMems.AddRange(goi.PhanMem);
        db.NhaPhanPhois.AddRange(goi.NhaPhanPhoi);
        db.LanNhapFiles.AddRange(goi.LanNhapFile);
        foreach (var ls in goi.LichSuGia) ls.MaLS = 0;   // cột IDENTITY: để CSDL tự đánh số lại
        db.LichSuGias.AddRange(goi.LichSuGia);
        db.KhachHangs.AddRange(goi.KhachHang);
        db.BaoGias.AddRange(goi.BaoGia);
        db.ChiTietBaoGias.AddRange(goi.ChiTietBaoGia);
        try
        {
            await db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            throw new BusinessException("Dữ liệu trong bản sao lưu không hợp lệ – đã hủy, dữ liệu hiện tại giữ nguyên.", ex);
        }

        // 3. Ảnh
        var soAnh = 0;
        using (var zip = ZipFile.OpenRead(fileSaoLuu))
        {
            Directory.CreateDirectory(anh.ThuMucAnh);
            foreach (var e in zip.Entries.Where(e => e.FullName.StartsWith("Images/") && e.Name.Length > 0))
            {
                e.ExtractToFile(Path.Combine(anh.ThuMucAnh, Path.GetFileName(e.Name)), overwrite: true);
                soAnh++;
            }
        }
        return new KetQuaSaoLuu(fileSaoLuu, new FileInfo(fileSaoLuu).Length, goi.TongBanGhi, soAnh);
    }

    private static async Task<T> DocMucAsync<T>(ZipArchive zip, string ten, JsonSerializerOptions? opts, CancellationToken ct)
    {
        var muc = zip.GetEntry(ten) ?? throw new KeyNotFoundException(ten);
        await using var s = muc.Open();
        return await JsonSerializer.DeserializeAsync<T>(s, opts, ct) ?? throw new JsonException("Rỗng");
    }
}
