using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Catalog.Services;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Catalog;

/// <summary>CSDL trống thì người dùng phải tự nhập được mọi thứ từ con số 0, kể cả hãng chưa có trong danh sách.</summary>
public class NhapTuCSDLTrongTests
{
    private static async Task<(DanhMucService DanhMuc, InMemoryDbFactory Db)> TaoAsync()
    {
        var f = new InMemoryDbFactory();
        await using (var db = f.CreateDbContext()) await DataSeeder.SeedAsync(db);
        return (new DanhMucService(new Repository<NhomLinhKien>(f), new Repository<Hang>(f), new Repository<Socket>(f), new Repository<ChipsetDoiCPU>(f)), f);
    }

    [Fact]
    public async Task HangMoi_DuocThemVaDungLaiLanSau()
    {
        var (dm, db) = await TaoAsync();

        var moi = await dm.LayHoacThemHangAsync("  TeamGroup ");
        var lanSau = await dm.LayHoacThemHangAsync("teamgroup");

        Assert.Equal(("TEAMGROUP", "TeamGroup"), (moi.MaHang, moi.TenHang));
        Assert.Equal(moi.MaHang, lanSau.MaHang);
        await using var kt = db.CreateDbContext();
        Assert.Equal(1, await kt.Hangs.CountAsync(h => h.MaHang == "TEAMGROUP"));
    }

    [Theory]
    [InlineData("asus", "ASUS")]
    [InlineData("GSkill", "GSKILL")]          // danh sách ghi "G.Skill"
    [InlineData(" Cooler  Master ", "COOLERMASTER")]
    public async Task GoTenHangDaCo_KhacHoaThuongHayDauCach_KhongTaoTrung(string go, string maHang)
    {
        var (dm, db) = await TaoAsync();
        await using var kt = db.CreateDbContext();
        var truoc = await kt.Hangs.CountAsync();

        Assert.Equal(maHang, (await dm.LayHoacThemHangAsync(go)).MaHang);

        Assert.Equal(truoc, await kt.Hangs.CountAsync());
    }

    /// <summary>Mã hãng chỉ dài 20 ký tự: hai tên dài giống nhau phần đầu vẫn phải là hai hãng.</summary>
    [Fact]
    public async Task HaiHangTenDai_TrungPhanDau_VanLaHaiHang()
    {
        var (dm, _) = await TaoAsync();
        var a = await dm.LayHoacThemHangAsync("Thiết bị công nghệ Minh Long An");
        var b = await dm.LayHoacThemHangAsync("Thiết bị công nghệ Minh Long Bình");
        Assert.NotEqual(a.MaHang, b.MaHang);
        Assert.True(b.MaHang.Length <= 20);
        Assert.Equal(b.MaHang, (await dm.LayHoacThemHangAsync("thiết bị công nghệ minh long bình")).MaHang);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!!!")]
    public async Task TenHangTrongHoacChiCoKyHieu_BaoLoi(string ten)
    {
        var (dm, _) = await TaoAsync();
        await Assert.ThrowsAsync<ValidationException>(() => dm.LayHoacThemHangAsync(ten));
    }

    /// <summary>Quy tắc R2 so đúng chữ với bảng chipset, nên form phải gợi ý sẵn cách ghi.</summary>
    [Theory]
    [InlineData(MaNhomLinhKien.CPU, "DoiCPU", "Core 12th")]
    [InlineData(MaNhomLinhKien.CPU, "DoiCPU", "Ryzen 9000")]
    [InlineData(MaNhomLinhKien.Mainboard, "Chipset", "B760")]
    public async Task ThongSoPhaiGhiDungChu_CoGoiYSan(string maNhom, string khoa, string goiY)
    {
        var (dm, _) = await TaoAsync();

        var truong = (await dm.LayTruongThongSoAsync(maNhom)).Single(t => t.Khoa == khoa);

        Assert.Equal(KieuTruong.GoiY, truong.Kieu);
        Assert.Contains(goiY, truong.LuaChon!);
        Assert.Equal(truong.LuaChon!.Distinct().Count(), truong.LuaChon!.Count);
    }
}
