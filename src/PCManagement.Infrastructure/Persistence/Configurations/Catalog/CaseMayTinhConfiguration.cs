using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class CaseMayTinhConfiguration : IEntityTypeConfiguration<CaseMayTinh>
{
    public void Configure(EntityTypeBuilder<CaseMayTinh> b)
    {
        b.ToTable("CaseMayTinh");
        b.Property(x => x.FormFactorToiDa).HasConversion<string>().HasMaxLength(10);
    }
}
