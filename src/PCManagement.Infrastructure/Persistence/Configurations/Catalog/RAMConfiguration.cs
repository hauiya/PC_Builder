using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class RAMConfiguration : IEntityTypeConfiguration<RAM>
{
    public void Configure(EntityTypeBuilder<RAM> b)
    {
        b.ToTable("RAM");
        b.Property(x => x.LoaiRAM).HasConversion<string>().HasMaxLength(10);
    }
}
