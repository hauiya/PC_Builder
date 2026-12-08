using System.Windows;
using System.Windows.Controls;
using PCManagement.Domain.Enums;

namespace PCManagement.WPF.Controls;

/// <summary>Biểu tượng xanh / vàng / đỏ. MucDo = null → không hiện gì (chưa chọn linh kiện).</summary>
public partial class BieuTuongTuongThich : UserControl
{
    public static readonly DependencyProperty MucDoProperty =
        DependencyProperty.Register(nameof(MucDo), typeof(MucDoLoi?), typeof(BieuTuongTuongThich));
    public static readonly DependencyProperty LyDoProperty =
        DependencyProperty.Register(nameof(LyDo), typeof(string), typeof(BieuTuongTuongThich));

    public BieuTuongTuongThich() => InitializeComponent();

    public MucDoLoi? MucDo { get => (MucDoLoi?)GetValue(MucDoProperty); set => SetValue(MucDoProperty, value); }
    public string? LyDo { get => (string?)GetValue(LyDoProperty); set => SetValue(LyDoProperty, value); }
}
