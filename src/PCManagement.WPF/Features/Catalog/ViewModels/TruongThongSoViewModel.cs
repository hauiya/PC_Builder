using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using PCManagement.Application.Catalog.Dtos;

namespace PCManagement.WPF.Features.Catalog.ViewModels;

/// <summary>Một ô nhập thông số kỹ thuật trên form (kiểu ô do <see cref="TruongThongSo.Kieu"/> quyết định).</summary>
public partial class TruongThongSoViewModel : ObservableObject
{
    public TruongThongSoViewModel(TruongThongSo truong, string? giaTri)
    {
        Truong = truong;
        _giaTri = giaTri ?? "";
        _coKhong = giaTri == "true";

        var daChon = (giaTri ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var lc in truong.LuaChon ?? [])
        {
            NhieuLuaChon.Add(new LuaChonCheck(lc) { DaChon = daChon.Contains(lc) });
        }
    }

    public TruongThongSo Truong { get; }
    public string NhanDayDu => Truong.DonVi is null ? Truong.Nhan : $"{Truong.Nhan} ({Truong.DonVi})";

    [ObservableProperty] private string _giaTri;
    [ObservableProperty] private bool _coKhong;

    public ObservableCollection<LuaChonCheck> NhieuLuaChon { get; } = [];

    public string LayGiaTri() => Truong.Kieu switch
    {
        KieuTruong.CoKhong => CoKhong ? "true" : "false",
        KieuTruong.NhieuLuaChon => string.Join(",", NhieuLuaChon.Where(l => l.DaChon).Select(l => l.Ten)),
        _ => GiaTri?.Trim() ?? "",
    };
}

public partial class LuaChonCheck(string ten) : ObservableObject
{
    public string Ten { get; } = ten;

    [ObservableProperty] private bool _daChon;
}
