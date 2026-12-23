using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PCManagement.WPF.Converters;

/// <summary>true → Collapsed, false → Visible.</summary>
public class InvertBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is Visibility.Collapsed;
}

/// <summary>null hoặc chuỗi rỗng → Collapsed.</summary>
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
        => value is null || value is string { Length: 0 } ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>0 → Visible (hiện dòng "chưa có…"), khác 0 → Collapsed.</summary>
public class SoKhongThanhHienConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is int n && n > 0 ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Bề rộng khung → số cột thẻ xếp vừa, mỗi cột rộng ít nhất bằng ConverterParameter.</summary>
public class SoCotConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => Math.Max(1, (int)((double)value / double.Parse((string)parameter, CultureInfo.InvariantCulture)));

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>15990000 → "15.990.000 ₫".</summary>
public class TienTeConverter : IValueConverter
{
    private static readonly CultureInfo Vi = new("vi-VN");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is decimal d ? d.ToString("#,##0", Vi) + " ₫" : "";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => decimal.TryParse((value as string)?.Replace("₫", "").Replace(".", "").Trim(), out var d) ? d : 0m;
}

/// <summary>Đường dẫn file ảnh → BitmapImage (không khóa file). null / file lỗi → null.</summary>
public class AnhConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string duongDan || !System.IO.File.Exists(duongDan)) return null;
        try
        {
            var bmp = new System.Windows.Media.Imaging.BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth = 400;
            bmp.UriSource = new Uri(duongDan);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
