using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class MainboardConfiguration : IEntityTypeConfiguration<Mainboard>
{
    public void Configure(EntityTypeBuilder<Mainboard> b)
    {
        b.ToTable("Mainboard");
        b.Property(x => x.MaSocket).HasMaxLength(20).IsRequired();
        b.Property(x => x.Chipset).HasMaxLength(30).IsRequired();
        b.Property(x => x.FormFactor).HasConversion<string>().HasMaxLength(10);
        b.Property(x => x.LoaiRAM).HasConversion<string>().HasMaxLength(10);
        b.HasOne(x => x.Socket).WithMany().HasForeignKey(x => x.MaSocket).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.MaSocket);
    }
}
