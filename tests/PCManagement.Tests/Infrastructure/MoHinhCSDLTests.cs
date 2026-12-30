using Microsoft.EntityFrameworkCore;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Tests.Infrastructure;

/// <summary>Kiểm tra mô hình EF dành cho SQL Server. Chỉ dựng mô hình trong bộ nhớ, không nối tới máy chủ nào.</summary>
public class MoHinhCSDLTests
{
    /// <summary>
    /// EF coi 0 và false là "chưa đặt" rồi dùng giá trị mặc định của cột, trừ khi được dặn trước (sentinel).
    /// Thiếu phần dặn đó thì linh kiện nhập bảo hành 0 tháng bị lưu thành 36 tháng.
    /// </summary>
    [Fact]
    public void CotCoGiaTriMacDinh_VanLuuDuocSo0VaFalse()
    {
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=khong-noi;Database=x").Options);

        var cot = db.Model.GetEntityTypes().SelectMany(e => e.GetDeclaredProperties())
            .Where(p => p.ClrType.IsValueType && p.TryGetDefaultValue(out var macDinh) && macDinh is not null).ToList();
        var biThay = cot.Where(p => !Equals(p.Sentinel, p.GetDefaultValue())).Select(p => $"{p.DeclaringType.ShortName()}.{p.Name}");

        Assert.NotEmpty(cot);
        Assert.Empty(biThay);
    }
}
