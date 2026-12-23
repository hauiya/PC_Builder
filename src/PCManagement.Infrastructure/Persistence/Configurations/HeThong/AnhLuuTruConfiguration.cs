using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.HeThong;

namespace PCManagement.Infrastructure.Persistence.Configurations.HeThong;

public class AnhLuuTruConfiguration : IEntityTypeConfiguration<AnhLuuTru>
{
    public void Configure(EntityTypeBuilder<AnhLuuTru> b)
    {
        b.ToTable("AnhLuuTru");
        b.HasKey(x => x.TenFile);
        b.Property(x => x.TenFile).HasMaxLength(260);
        b.Property(x => x.NoiDung).IsRequired();
    }
}
