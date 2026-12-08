using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Infrastructure.Persistence.Configurations.Recommendation;

public class PhanMemConfiguration : IEntityTypeConfiguration<PhanMem>
{
    public void Configure(EntityTypeBuilder<PhanMem> b)
    {
        b.ToTable("PhanMem");
        b.HasKey(x => x.MaPM);
        b.Property(x => x.MaPM).HasMaxLength(20);
        b.Property(x => x.TenPM).HasMaxLength(100).IsRequired();
    }
}
