using System.Windows;
using System.Windows.Controls;

namespace PCManagement.WPF.Controls;

public enum LoaiThongBao { Loi, ThanhCong, CanhBao }

/// <summary>Hộp thông báo ở đầu màn hình. NoiDung trống thì tự ẩn.</summary>
public partial class HopThongBao : UserControl
{
    public static readonly DependencyProperty NoiDungProperty =
        DependencyProperty.Register(nameof(NoiDung), typeof(string), typeof(HopThongBao));
    public static readonly DependencyProperty LoaiProperty =
        DependencyProperty.Register(nameof(Loai), typeof(LoaiThongBao), typeof(HopThongBao));

    public HopThongBao() => InitializeComponent();

    public string? NoiDung { get => (string?)GetValue(NoiDungProperty); set => SetValue(NoiDungProperty, value); }
    public LoaiThongBao Loai { get => (LoaiThongBao)GetValue(LoaiProperty); set => SetValue(LoaiProperty, value); }
}
