using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Import;

namespace PCManagement.Infrastructure.Persistence.Configurations.Import;

public class NhaPhanPhoiConfiguration : IEntityTypeConfiguration<NhaPhanPhoi>
{
    public void Configure(EntityTypeBuilder<NhaPhanPhoi> b)
    {
        b.ToTable("NhaPhanPhoi");
        b.HasKey(x => x.MaNPP);
        b.Property(x => x.MaNPP).HasMaxLength(20);
        b.Property(x => x.TenNPP).HasMaxLength(100).IsRequired();
    }
}
