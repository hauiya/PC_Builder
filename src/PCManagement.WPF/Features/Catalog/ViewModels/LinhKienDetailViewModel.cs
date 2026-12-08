using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.WPF.Common;
using PCManagement.WPF.Services;

namespace PCManagement.WPF.Features.Catalog.ViewModels;

public record DongThongSo(string Nhan, string GiaTri);

/// <summary>Màn chi tiết: ảnh, thông tin chung, thông số kỹ thuật, lịch sử giá. Tham số: MaLK.</summary>
public partial class LinhKienDetailViewModel(
    ILinhKienService linhKienService,
    IDanhMucService danhMucService,
    INavigationService navigation,
    IDialogService dialog) : BaseViewModel, INavigationAware
{
    [ObservableProperty] private LinhKienChiTietDto? _linhKien;

    public ObservableCollection<DongThongSo> ThongSos { get; } = [];
    public ObservableCollection<LichSuGiaDto> LichSuGias { get; } = [];

    public Task OnNavigatedToAsync(object? thamSo)
        => thamSo is string maLK ? TaiAsync(maLK) : Task.CompletedTask;

    private Task TaiAsync(string maLK) => ChayAsync(async () =>
    {
        var lk = await linhKienService.LayChiTietAsync(maLK)
                 ?? throw new NotFoundException("linh kiện", maLK);
        var truongs = await danhMucService.LayTruongThongSoAsync(lk.MaNhom);
        var lichSu = await linhKienService.LayLichSuGiaAsync(maLK);

        LinhKien = lk;
        ThongSos.Clear();
        foreach (var t in truongs)
        {
            lk.ThongSo.TryGetValue(t.Khoa, out var v);
            ThongSos.Add(new DongThongSo(t.Nhan, HienThi(t, v)));
        }
        LichSuGias.Clear();
        foreach (var l in lichSu) LichSuGias.Add(l);
    });

    private static string HienThi(TruongThongSo t, string? giaTri)
    {
        if (string.IsNullOrWhiteSpace(giaTri)) return "—";
        return t.Kieu switch
        {
            KieuTruong.CoKhong => giaTri == "true" ? "Có" : "Không",
            KieuTruong.NhieuLuaChon => giaTri.Replace(",", ", "),
            KieuTruong.LuaChon when giaTri is "Khi" => "Tản khí",
            KieuTruong.LuaChon when giaTri is "Nuoc" => "Tản nước",
            _ => t.DonVi is null ? giaTri : $"{giaTri} {t.DonVi}",
        };
    }

    [RelayCommand]
    private Task QuayLaiAsync() => navigation.NavigateToAsync<LinhKienListViewModel>();

    [RelayCommand]
    private Task SuaAsync()
        => LinhKien is null ? Task.CompletedTask : navigation.NavigateToAsync<LinhKienEditViewModel>(LinhKien.MaLK);

    [RelayCommand]
    private Task NhanBanAsync() => ChayAsync(async () =>
    {
        if (LinhKien is null) return;
        var maMoi = await linhKienService.NhanBanAsync(LinhKien.MaLK);
        await navigation.NavigateToAsync<LinhKienEditViewModel>(maMoi);
    });

    [RelayCommand]
    private Task AnHienAsync() => ChayAsync(async () =>
    {
        if (LinhKien is null) return;
        if (!LinhKien.DaAn && !dialog.XacNhan(
                $"Ẩn \"{LinhKien.TenLK}\"?\n\nLinh kiện bị ẩn sẽ không xuất hiện khi tư vấn cấu hình.", "Ẩn linh kiện"))
        {
            return;
        }
        await linhKienService.AnAsync(LinhKien.MaLK, !LinhKien.DaAn);
        await TaiAsync(LinhKien.MaLK);
    });
}
