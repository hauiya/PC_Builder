using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class HangConfiguration : IEntityTypeConfiguration<Hang>
{
    public void Configure(EntityTypeBuilder<Hang> b)
    {
        b.ToTable("Hang");
        b.HasKey(x => x.MaHang);
        b.Property(x => x.MaHang).HasMaxLength(20);
        b.Property(x => x.TenHang).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.TenHang).IsUnique();
    }
}
