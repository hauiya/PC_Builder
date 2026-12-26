using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace PCManagement.WPF.Controls;

/// <summary>Một hàng thẻ. SoCot giữ cho hàng cuối (ít thẻ hơn) vẫn thẳng cột với các hàng trên.</summary>
public record HangThe(IReadOnlyList<object> The, int SoCot);

/// <summary>
/// Lưới thẻ có thanh cuộn, chỉ dựng những hàng đang nhìn thấy (WPF không có sẵn WrapPanel / UniformGrid ảo hóa).
/// Cách làm: chia Nguon thành từng hàng rồi đưa vào VirtualizingStackPanel. Mẫu hiển thị ở Resources/Styles/CardStyles.xaml.
/// Cách dùng: &lt;c:LuoiThe Nguon="{Binding ...}" RongToiThieu="190" ItemTemplate="..."/&gt;, ItemTemplate là mẫu của một thẻ.
/// </summary>
public class LuoiThe : Control
{
    public static readonly DependencyProperty NguonProperty = DependencyProperty.Register(
        nameof(Nguon), typeof(IEnumerable), typeof(LuoiThe), new PropertyMetadata(null, (d, _) => ((LuoiThe)d).ChiaHang()));

    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(
        nameof(ItemTemplate), typeof(DataTemplate), typeof(LuoiThe));

    private static readonly DependencyPropertyKey HangsKey = DependencyProperty.RegisterReadOnly(
        nameof(Hangs), typeof(IReadOnlyList<HangThe>), typeof(LuoiThe), new PropertyMetadata(null));
    public static readonly DependencyProperty HangsProperty = HangsKey.DependencyProperty;

    private int _soCot;   // 0 = chưa biết bề rộng

    public IEnumerable? Nguon { get => (IEnumerable?)GetValue(NguonProperty); set => SetValue(NguonProperty, value); }
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public IReadOnlyList<HangThe>? Hangs => (IReadOnlyList<HangThe>?)GetValue(HangsProperty);

    /// <summary>Mỗi cột rộng ít nhất chừng này.</summary>
    public double RongToiThieu { get; set; } = 190;

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        var soCot = Math.Max(1, (int)(ActualWidth / RongToiThieu));
        if (soCot == _soCot) return;
        _soCot = soCot;
        ChiaHang();
    }

    private void ChiaHang()
    {
        if (_soCot == 0) return;
        SetValue(HangsKey, Nguon?.Cast<object>().Chunk(_soCot).Select(the => new HangThe(the, _soCot)).ToList());
    }
}
