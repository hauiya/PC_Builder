using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class TanNhietConfiguration : IEntityTypeConfiguration<TanNhiet>
{
    public void Configure(EntityTypeBuilder<TanNhiet> b)
    {
        b.ToTable("TanNhiet");
        b.Property(x => x.Loai).HasConversion<string>().HasMaxLength(10);
    }
}
