using System.Windows;

namespace PCManagement.WPF.Controls;

/// <summary>Biểu tượng đứng trước chữ trong nút chính / nút phụ, ví dụ c:Nut.BieuTuong="&#xE74E;" (vẽ trong ButtonStyles.xaml).</summary>
public static class Nut
{
    public static readonly DependencyProperty BieuTuongProperty =
        DependencyProperty.RegisterAttached("BieuTuong", typeof(string), typeof(Nut));

    public static string? GetBieuTuong(DependencyObject o) => (string?)o.GetValue(BieuTuongProperty);
    public static void SetBieuTuong(DependencyObject o, string? value) => o.SetValue(BieuTuongProperty, value);
}
