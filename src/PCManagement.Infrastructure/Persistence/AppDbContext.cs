using Microsoft.EntityFrameworkCore;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Import;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Infrastructure.Persistence;

/// <summary>
/// ★ Chỉ Database Lead sửa. Cấu hình chi tiết từng bảng nằm ở thư mục Configurations
/// (mỗi entity 1 file), được nạp tự động bằng ApplyConfigurationsFromAssembly.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Danh mục
    public DbSet<NhomLinhKien> NhomLinhKiens => Set<NhomLinhKien>();
    public DbSet<Hang> Hangs => Set<Hang>();
    public DbSet<Socket> Sockets => Set<Socket>();
    public DbSet<LinhKien> LinhKiens => Set<LinhKien>();
    public DbSet<CPU> CPUs => Set<CPU>();
    public DbSet<Mainboard> Mainboards => Set<Mainboard>();
    public DbSet<RAM> RAMs => Set<RAM>();
    public DbSet<VGA> VGAs => Set<VGA>();
    public DbSet<OCung> OCungs => Set<OCung>();
    public DbSet<PSU> PSUs => Set<PSU>();
    public DbSet<CaseMayTinh> Cases => Set<CaseMayTinh>();
    public DbSet<TanNhiet> TanNhiets => Set<TanNhiet>();
    public DbSet<TanNhietSocket> TanNhietSockets => Set<TanNhietSocket>();
    public DbSet<ChipsetDoiCPU> ChipsetDoiCPUs => Set<ChipsetDoiCPU>();
    public DbSet<LichSuGia> LichSuGias => Set<LichSuGia>();
    // Đề xuất
    public DbSet<HoSoNhuCau> HoSoNhuCaus => Set<HoSoNhuCau>();
    public DbSet<PhanBoNganSach> PhanBoNganSachs => Set<PhanBoNganSach>();
    public DbSet<PhanMem> PhanMems => Set<PhanMem>();
    // Báo giá
    public DbSet<KhachHang> KhachHangs => Set<KhachHang>();
    public DbSet<BaoGia> BaoGias => Set<BaoGia>();
    public DbSet<ChiTietBaoGia> ChiTietBaoGias => Set<ChiTietBaoGia>();
    // Nhập dữ liệu
    public DbSet<NhaPhanPhoi> NhaPhanPhois => Set<NhaPhanPhoi>();
    public DbSet<LanNhapFile> LanNhapFiles => Set<LanNhapFile>();
    // Hệ thống
    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<CaiDat> CaiDats => Set<CaiDat>();
    public DbSet<AnhLuuTru> AnhLuuTrus => Set<AnhLuuTru>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation("Vietnamese_CI_AS");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        // Tiền VNĐ: DECIMAL(18,0). Tỷ lệ (%) khai báo riêng DECIMAL(5,2) trong Configuration.
        b.Properties<decimal>().HavePrecision(18, 0);
        b.Properties<DateTime>().HaveColumnType("datetime2");
    }
}
