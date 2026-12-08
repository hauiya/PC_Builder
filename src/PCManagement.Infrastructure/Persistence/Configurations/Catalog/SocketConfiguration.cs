using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

public class SocketConfiguration : IEntityTypeConfiguration<Socket>
{
    public void Configure(EntityTypeBuilder<Socket> b)
    {
        b.ToTable("Socket");
        b.HasKey(x => x.MaSocket);
        b.Property(x => x.MaSocket).HasMaxLength(20);
        b.Property(x => x.TenSocket).HasMaxLength(50).IsRequired();
    }
}
