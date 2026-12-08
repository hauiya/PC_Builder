using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Common;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Infrastructure.Backup;

public sealed class SaoLuuService(
    IDbContextFactory<AppDbContext> factory,
    IImageStorage imageStorage,
    string? thuMucTuDong = null) : IBackupService
{
    private const int PhienBanDinhDang = 1;
    private const string TenDuLieu = "dulieu.json";
    private const string TenThongTin = "thongtin.json";
    private static readonly JsonSerializerOptions JsonOptions = new();

    public string ThuMucTuDong { get; } = thuMucTuDong ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PCManagement", "SaoLuuTuDong");

    public async Task<KetQuaSaoLuu> SaoLuuAsync(string thuMucDich, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(thuMucDich))
            throw new ValidationException("Vui lòng chọn thư mục lưu bản sao lưu.");

        Directory.CreateDirectory(thuMucDich);
        var tenFile = $"PCManagement_SaoLuu_{DateTime.Now:yyyyMMdd_HHmmssfff}_{Guid.NewGuid():N}.zip";
        var duongDan = Path.Combine(thuMucDich, tenFile);
        var tam = duongDan + ".tmp";

        try
        {
            await using var db = await factory.CreateDbContextAsync(ct);
            var banGhi = await DocDuLieuAsync(db, ct);
            var soAnh = 0;

            await using (var stream = new FileStream(tam, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: false))
            {
                await GhiJsonAsync(archive, TenDuLieu, new DuLieuLuuTru(PhienBanDinhDang, banGhi), ct);
                await GhiJsonAsync(archive, TenThongTin, new ThongTinLuuTru(PhienBanDinhDang, DateTimeOffset.UtcNow), ct);
                soAnh = await ThemAnhAsync(archive, ct);
            }

            File.Move(tam, duongDan);
            await CapNhatThoiDiemAsync(db, ct);
            return new KetQuaSaoLuu(duongDan, new FileInfo(duongDan).Length, banGhi.Count, soAnh);
        }
        finally
        {
            if (File.Exists(tam)) File.Delete(tam);
        }
    }

    public async Task<KetQuaSaoLuu> KhoiPhucAsync(string fileSaoLuu, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(fileSaoLuu) || !File.Exists(fileSaoLuu))
            throw new ValidationException("Không tìm thấy file sao lưu.");

        await using var db = await factory.CreateDbContextAsync(ct);
        ZipArchive archive;
        try
        {
            archive = ZipFile.OpenRead(fileSaoLuu);
        }
        catch (InvalidDataException ex)
        {
            throw new ValidationException($"File sao lưu bị hỏng: {ex.Message}");
        }

        using var archiveScope = archive;
        var duLieu = await DocVaKiemTraLuuTruAsync(archive, db, ct);
        var cacAnh = archive.Entries.Where(e => e.FullName.StartsWith("Images/", StringComparison.Ordinal)).ToList();
        KiemTraDuongDanAnh(cacAnh);

        Directory.CreateDirectory(ThuMucTuDong);
        await SaoLuuAsync(ThuMucTuDong, ct);

        var thuMucAnh = Path.GetFullPath(imageStorage.ThuMucAnh);
        var thuMucCha = Path.GetDirectoryName(thuMucAnh)
            ?? throw new InvalidOperationException("Không xác định được thư mục ảnh.");
        Directory.CreateDirectory(thuMucCha);
        var thuMucTam = Path.Combine(thuMucCha, ".pcmanagement-restore-" + Guid.NewGuid().ToString("N"));
        var thuMucCu = thuMucAnh + ".previous-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(thuMucTam);

        var daChuyenThuMucCu = false;
        var daDatThuMucMoi = false;
        try
        {
            await GiaiNenAnhAsync(cacAnh, thuMucTam, ct);
            await using var transaction = db.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory"
                ? null
                : await db.Database.BeginTransactionAsync(ct);
            await XoaDuLieuAsync(db, ct);
            await GhiDuLieuAsync(db, duLieu.BanGhi, ct);

            if (Directory.Exists(thuMucAnh))
            {
                Directory.Move(thuMucAnh, thuMucCu);
                daChuyenThuMucCu = true;
            }

            Directory.Move(thuMucTam, thuMucAnh);
            daDatThuMucMoi = true;
            if (transaction is not null) await transaction.CommitAsync(ct);
        }
        catch
        {
            if (daDatThuMucMoi && Directory.Exists(thuMucAnh))
                Directory.Delete(thuMucAnh, recursive: true);
            if (daChuyenThuMucCu && Directory.Exists(thuMucCu))
                Directory.Move(thuMucCu, thuMucAnh);
            throw;
        }
        finally
        {
            if (Directory.Exists(thuMucTam)) Directory.Delete(thuMucTam, recursive: true);
        }

        if (Directory.Exists(thuMucCu)) Directory.Delete(thuMucCu, recursive: true);
        return new KetQuaSaoLuu(fileSaoLuu, new FileInfo(fileSaoLuu).Length, duLieu.BanGhi.Count, cacAnh.Count);
    }

    private async Task<List<BangGhiLuuTru>> DocDuLieuAsync(AppDbContext db, CancellationToken ct)
    {
        var ketQua = new List<BangGhiLuuTru>();
        foreach (var goc in db.Model.GetEntityTypes().Where(e => e.BaseType is null && !e.IsOwned()))
        {
            var setMethod = typeof(DbContext).GetMethods()
                .Single(m => m.Name == nameof(DbContext.Set) && m.IsGenericMethodDefinition && m.GetParameters().Length == 0)
                .MakeGenericMethod(goc.ClrType);
            var query = (IQueryable)setMethod.Invoke(db, null)!;
            var entities = await Queryable.Cast<object>(query).ToListAsync(ct);

            foreach (var entity in entities)
            {
                var entry = db.Entry(entity);
                var properties = entry.Metadata.GetProperties().ToDictionary(
                    p => p.Name,
                    p => JsonSerializer.SerializeToElement(entry.Property(p.Name).CurrentValue, p.ClrType, JsonOptions),
                    StringComparer.Ordinal);
                ketQua.Add(new BangGhiLuuTru(entry.Metadata.ClrType.FullName!, properties));
            }
        }

        return ketQua;
    }

    private async Task<int> ThemAnhAsync(ZipArchive archive, CancellationToken ct)
    {
        if (!Directory.Exists(imageStorage.ThuMucAnh)) return 0;

        var gocAnh = Path.GetFullPath(imageStorage.ThuMucAnh);
        var soAnh = 0;
        foreach (var file in Directory.EnumerateFiles(gocAnh, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            var tuongDoi = Path.GetRelativePath(gocAnh, file).Replace('\\', '/');
            var entry = archive.CreateEntry("Images/" + tuongDoi, CompressionLevel.Optimal);
            await using var dich = entry.Open();
            await using var nguon = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
            await nguon.CopyToAsync(dich, ct);
            soAnh++;
        }

        return soAnh;
    }

    private static async Task GhiJsonAsync<T>(ZipArchive archive, string ten, T giaTri, CancellationToken ct)
    {
        var entry = archive.CreateEntry(ten, CompressionLevel.Optimal);
        await using var stream = entry.Open();
        await JsonSerializer.SerializeAsync(stream, giaTri, JsonOptions, ct);
    }

    private static async Task<DuLieuLuuTru> DocVaKiemTraLuuTruAsync(ZipArchive archive, AppDbContext db, CancellationToken ct)
    {
        var entryDuLieu = archive.GetEntry(TenDuLieu)
            ?? throw new ValidationException("File sao lưu thiếu dữ liệu.");
        var entryThongTin = archive.GetEntry(TenThongTin)
            ?? throw new ValidationException("File sao lưu thiếu thông tin định dạng.");

        try
        {
            await using var streamThongTin = entryThongTin.Open();
            var thongTin = await JsonSerializer.DeserializeAsync<ThongTinLuuTru>(streamThongTin, JsonOptions, ct);
            if (thongTin?.PhienBan != PhienBanDinhDang)
                throw new ValidationException("Phiên bản file sao lưu không được hỗ trợ.");

            await using var streamDuLieu = entryDuLieu.Open();
            var duLieu = await JsonSerializer.DeserializeAsync<DuLieuLuuTru>(streamDuLieu, JsonOptions, ct);
            if (duLieu is null || duLieu.PhienBan != PhienBanDinhDang)
                throw new ValidationException("Dữ liệu trong file sao lưu không hợp lệ.");

            KiemTraBanGhi(duLieu.BanGhi, db);
            return duLieu;
        }
        catch (JsonException ex)
        {
            throw new ValidationException($"Dữ liệu trong file sao lưu không hợp lệ: {ex.Message}");
        }
        catch (InvalidDataException ex)
        {
            throw new ValidationException($"File sao lưu bị hỏng: {ex.Message}");
        }
    }

    private static void KiemTraBanGhi(IEnumerable<BangGhiLuuTru> banGhi, AppDbContext db)
    {
        foreach (var dong in banGhi)
        {
            var entityType = db.Model.FindEntityType(dong.Loai)
                ?? throw new ValidationException("File sao lưu chứa loại dữ liệu không được hỗ trợ.");
            if (entityType.IsOwned() || entityType.ClrType.IsAbstract)
                throw new ValidationException("File sao lưu chứa loại dữ liệu không hợp lệ.");

            var tenThuocTinh = entityType.GetProperties().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
            if (dong.ThuocTinh.Keys.Any(k => !tenThuocTinh.Contains(k)))
                throw new ValidationException("File sao lưu chứa thuộc tính dữ liệu không được hỗ trợ.");
        }
    }

    private static void KiemTraDuongDanAnh(IEnumerable<ZipArchiveEntry> entries)
    {
        foreach (var entry in entries)
        {
            var ten = entry.FullName.Replace('\\', '/');
            var phan = ten.Split('/');
            if (phan.Length < 2 || phan[0] != "Images" ||
                phan.Skip(1).Any(p => p is "" or "." or "..") ||
                Path.IsPathRooted(ten))
                throw new ValidationException("File sao lưu chứa đường dẫn ảnh không hợp lệ.");
        }
    }

    private static async Task GiaiNenAnhAsync(IEnumerable<ZipArchiveEntry> entries, string thuMucDich, CancellationToken ct)
    {
        var goc = Path.GetFullPath(thuMucDich) + Path.DirectorySeparatorChar;
        foreach (var entry in entries)
        {
            ct.ThrowIfCancellationRequested();
            var tuongDoi = entry.FullName.Replace('\\', '/').Substring("Images/".Length);
            var dich = Path.GetFullPath(Path.Combine(thuMucDich, tuongDoi.Replace('/', Path.DirectorySeparatorChar)));
            if (!dich.StartsWith(goc, StringComparison.OrdinalIgnoreCase))
                throw new ValidationException("File sao lưu chứa đường dẫn ảnh không hợp lệ.");

            Directory.CreateDirectory(Path.GetDirectoryName(dich)!);
            await using var nguon = entry.Open();
            await using var streamDich = new FileStream(dich, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await nguon.CopyToAsync(streamDich, ct);
        }
    }

    private static async Task XoaDuLieuAsync(AppDbContext db, CancellationToken ct)
    {
        foreach (var goc in db.Model.GetEntityTypes().Where(e => e.BaseType is null && !e.IsOwned()))
        {
            var setMethod = typeof(DbContext).GetMethods()
                .Single(m => m.Name == nameof(DbContext.Set) && m.IsGenericMethodDefinition && m.GetParameters().Length == 0)
                .MakeGenericMethod(goc.ClrType);
            var query = (IQueryable)setMethod.Invoke(db, null)!;
            db.RemoveRange(await Queryable.Cast<object>(query).ToListAsync(ct));
        }

        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
    }

    private static async Task GhiDuLieuAsync(AppDbContext db, IEnumerable<BangGhiLuuTru> banGhi, CancellationToken ct)
    {
        foreach (var dong in banGhi)
        {
            var entityType = db.Model.FindEntityType(dong.Loai)!;
            var entity = Activator.CreateInstance(entityType.ClrType, nonPublic: true)
                ?? throw new ValidationException("Không thể khôi phục loại dữ liệu trong file sao lưu.");

            foreach (var property in entityType.GetProperties())
            {
                if (!dong.ThuocTinh.TryGetValue(property.Name, out var jsonValue)) continue;
                var value = jsonValue.Deserialize(property.ClrType, JsonOptions);
                if (property.PropertyInfo is { CanWrite: true } propertyInfo)
                    propertyInfo.SetValue(entity, value);
                else if (property.FieldInfo is { } fieldInfo)
                    fieldInfo.SetValue(entity, value);
            }

            db.Add(entity);
            var entry = db.Entry(entity);
            foreach (var property in entityType.GetProperties().Where(p => p.IsShadowProperty()))
            {
                if (dong.ThuocTinh.TryGetValue(property.Name, out var jsonValue))
                    entry.Property(property.Name).CurrentValue = jsonValue.Deserialize(property.ClrType, JsonOptions);
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task CapNhatThoiDiemAsync(AppDbContext db, CancellationToken ct)
    {
        var caiDat = await db.CaiDats.FindAsync([KhoaCaiDat.LanSaoLuuCuoi], ct);
        if (caiDat is null)
            db.CaiDats.Add(new Domain.Entities.HeThong.CaiDat
            {
                Khoa = KhoaCaiDat.LanSaoLuuCuoi,
                GiaTri = DateTimeOffset.Now.ToString("O"),
            });
        else
            caiDat.GiaTri = DateTimeOffset.Now.ToString("O");

        await db.SaveChangesAsync(ct);
    }

    private sealed record DuLieuLuuTru(int PhienBan, List<BangGhiLuuTru> BanGhi);
    private sealed record ThongTinLuuTru(int PhienBan, DateTimeOffset TaoLuc);
    private sealed record BangGhiLuuTru(string Loai, Dictionary<string, JsonElement> ThuocTinh);
}
