using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.HeThong;

namespace PCManagement.Infrastructure.Persistence.Configurations.HeThong;

public class CaiDatConfiguration : IEntityTypeConfiguration<CaiDat>
{
    public void Configure(EntityTypeBuilder<CaiDat> b)
    {
        b.ToTable("CaiDat");
        b.HasKey(x => x.Khoa);
        b.Property(x => x.Khoa).HasMaxLength(50);
        b.Property(x => x.GiaTri).HasMaxLength(500).IsRequired();
    }
}
