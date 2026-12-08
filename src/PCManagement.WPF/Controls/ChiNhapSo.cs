using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PCManagement.WPF.Controls;

/// <summary>
/// Attached property cho TextBox: chỉ cho gõ / dán chữ số 0–9 (dùng cho ô số điện thoại).
/// Cách dùng: &lt;TextBox c:ChiNhapSo.BatBuoc="True" MaxLength="10"/&gt;
/// </summary>
public static class ChiNhapSo
{
    public static readonly DependencyProperty BatBuocProperty = DependencyProperty.RegisterAttached(
        "BatBuoc", typeof(bool), typeof(ChiNhapSo), new PropertyMetadata(false, KhiDoi));

    public static bool GetBatBuoc(DependencyObject d) => (bool)d.GetValue(BatBuocProperty);
    public static void SetBatBuoc(DependencyObject d, bool value) => d.SetValue(BatBuocProperty, value);

    private static void KhiDoi(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox tb) return;
        if ((bool)e.NewValue)
        {
            tb.PreviewTextInput += ChanKyTu;
            tb.PreviewKeyDown += ChanDauCach;
            DataObject.AddPastingHandler(tb, LocKhiDan);
            InputMethod.SetIsInputMethodEnabled(tb, false); // tắt bộ gõ tiếng Việt trong ô này
        }
        else
        {
            tb.PreviewTextInput -= ChanKyTu;
            tb.PreviewKeyDown -= ChanDauCach;
            DataObject.RemovePastingHandler(tb, LocKhiDan);
        }
    }

    private static bool ToanSo(string s) => s.All(char.IsAsciiDigit);

    private static void ChanKyTu(object sender, TextCompositionEventArgs e) => e.Handled = !ToanSo(e.Text);

    private static void ChanDauCach(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space) e.Handled = true;
    }

    private static void LocKhiDan(object sender, DataObjectPastingEventArgs e)
    {
        if (sender is not TextBox tb) return;
        e.CancelCommand();
        if (e.SourceDataObject.GetData(DataFormats.UnicodeText) is not string chu) return;
        var so = new string(chu.Where(char.IsAsciiDigit).ToArray());
        if (so.Length == 0) return;
        var conCho = tb.MaxLength > 0 ? tb.MaxLength - (tb.Text.Length - tb.SelectionLength) : so.Length;
        if (conCho <= 0) return;
        tb.SelectedText = so.Length > conCho ? so[..conCho] : so;
        tb.CaretIndex = tb.SelectionStart + tb.SelectionLength;
        tb.SelectionLength = 0;
    }
}
