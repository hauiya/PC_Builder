using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PCManagement.WPF.Features.Dashboard;

/// <summary>0 → Visible (hiện dòng "chưa có…"), khác 0 → Collapsed.</summary>
public class SoKhongThanhHienConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is int n && n > 0 ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
