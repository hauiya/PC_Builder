using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class PSUConfiguration : IEntityTypeConfiguration<PSU>
{
    public void Configure(EntityTypeBuilder<PSU> b)
    {
        b.ToTable("PSU");
        b.Property(x => x.ChuanHieuSuat).HasMaxLength(20);
    }
}
