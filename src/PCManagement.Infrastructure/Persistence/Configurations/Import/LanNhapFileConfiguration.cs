using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Import;

namespace PCManagement.Infrastructure.Persistence.Configurations.Import;

public class LanNhapFileConfiguration : IEntityTypeConfiguration<LanNhapFile>
{
    public void Configure(EntityTypeBuilder<LanNhapFile> b)
    {
        b.ToTable("LanNhapFile");
        b.HasKey(x => x.MaLan);
        b.Property(x => x.MaLan).HasMaxLength(20);
        b.Property(x => x.MaNPP).HasMaxLength(20).IsRequired();
        b.Property(x => x.MaND).HasMaxLength(20).IsRequired();
        b.Property(x => x.TenFile).HasMaxLength(260).IsRequired();
        b.Property(x => x.ThoiGian).HasDefaultValueSql("SYSDATETIME()");
        b.HasOne(x => x.NhaPhanPhoi).WithMany(n => n.LanNhapFiles).HasForeignKey(x => x.MaNPP).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaND).OnDelete(DeleteBehavior.Restrict);
    }
}
