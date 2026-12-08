using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class ChipsetDoiCPUConfiguration : IEntityTypeConfiguration<ChipsetDoiCPU>
{
    public void Configure(EntityTypeBuilder<ChipsetDoiCPU> b)
    {
        b.ToTable("ChipsetDoiCPU");
        b.HasKey(x => new { x.Chipset, x.DoiCPU });
        b.Property(x => x.Chipset).HasMaxLength(30);
        b.Property(x => x.DoiCPU).HasMaxLength(50);
    }
}
