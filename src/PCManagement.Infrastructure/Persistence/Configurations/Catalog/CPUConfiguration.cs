using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class CPUConfiguration : IEntityTypeConfiguration<CPU>
{
    public void Configure(EntityTypeBuilder<CPU> b)
    {
        b.ToTable("CPU");
        b.Property(x => x.MaSocket).HasMaxLength(20).IsRequired();
        b.Property(x => x.DoiCPU).HasMaxLength(50).IsRequired();
        b.Property(x => x.LoaiRAMHoTro).HasMaxLength(20).IsRequired();
        b.HasOne(x => x.Socket).WithMany().HasForeignKey(x => x.MaSocket).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.MaSocket);
        b.HasIndex(x => x.DiemHieuNang);
    }
}
