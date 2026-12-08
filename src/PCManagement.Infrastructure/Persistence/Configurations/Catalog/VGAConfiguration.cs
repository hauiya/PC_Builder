using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class VGAConfiguration : IEntityTypeConfiguration<VGA>
{
    public void Configure(EntityTypeBuilder<VGA> b)
    {
        b.ToTable("VGA");
        b.HasIndex(x => x.DiemHieuNang);
    }
}
