using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class LichSuGiaConfiguration : IEntityTypeConfiguration<LichSuGia>
{
    public void Configure(EntityTypeBuilder<LichSuGia> b)
    {
        b.ToTable("LichSuGia");
        b.HasKey(x => x.MaLS);
        b.Property(x => x.MaLS).UseIdentityColumn();
        b.Property(x => x.MaLK).HasMaxLength(20).IsRequired();
        b.Property(x => x.LoaiGia).HasConversion<string>().HasMaxLength(10);
        b.Property(x => x.Nguon).HasConversion<string>().HasMaxLength(10);
        b.Property(x => x.MaLan).HasMaxLength(20);
        b.Property(x => x.MaND).HasMaxLength(20).IsRequired();
        b.Property(x => x.NgayThayDoi).HasDefaultValueSql("SYSDATETIME()");

        b.HasOne(x => x.LinhKien).WithMany(l => l.LichSuGias).HasForeignKey(x => x.MaLK).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.LanNhapFile).WithMany(l => l.LichSuGias).HasForeignKey(x => x.MaLan).OnDelete(DeleteBehavior.ClientSetNull);
        b.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaND).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.MaLK, x.NgayThayDoi });
    }
}
