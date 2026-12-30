using System.Windows;
using System.Windows.Controls;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.WPF.Features.Catalog.ViewModels;

namespace PCManagement.WPF.Features.Catalog.Views;

/// <summary>Chọn kiểu ô nhập (số, chữ, chữ có gợi ý, combobox, checkbox, nhiều lựa chọn) theo KieuTruong.</summary>
public class TruongThongSoTemplateSelector : DataTemplateSelector
{
    public DataTemplate? So { get; set; }
    public DataTemplate? Chu { get; set; }
    public DataTemplate? GoiY { get; set; }
    public DataTemplate? LuaChon { get; set; }
    public DataTemplate? CoKhong { get; set; }
    public DataTemplate? NhieuLuaChon { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
        => (item as TruongThongSoViewModel)?.Truong.Kieu switch
        {
            KieuTruong.So => So,
            KieuTruong.Chu => Chu,
            KieuTruong.GoiY => GoiY,
            KieuTruong.LuaChon => LuaChon,
            KieuTruong.CoKhong => CoKhong,
            KieuTruong.NhieuLuaChon => NhieuLuaChon,
            _ => base.SelectTemplate(item, container),
        };
}
