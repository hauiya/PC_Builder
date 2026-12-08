using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Configurations.Catalog;

/// <summary>Bảng nối n-n TanNhiet – Socket.</summary>
public class TanNhietSocketConfiguration : IEntityTypeConfiguration<TanNhietSocket>
{
    public void Configure(EntityTypeBuilder<TanNhietSocket> b)
    {
        b.ToTable("TanNhiet_Socket");
        b.HasKey(x => new { x.MaLK, x.MaSocket });
        b.Property(x => x.MaLK).HasMaxLength(20);
        b.Property(x => x.MaSocket).HasMaxLength(20);
        b.HasOne(x => x.TanNhiet).WithMany(t => t.TanNhietSockets).HasForeignKey(x => x.MaLK).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Socket).WithMany(s => s.TanNhietSockets).HasForeignKey(x => x.MaSocket).OnDelete(DeleteBehavior.Restrict);
    }
}
