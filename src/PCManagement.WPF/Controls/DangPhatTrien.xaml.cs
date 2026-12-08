using System.Windows;
using System.Windows.Controls;

namespace PCManagement.WPF.Controls;

/// <summary>Code-behind chỉ khai báo DependencyProperty (thuần giao diện), không có nghiệp vụ.</summary>
public partial class DangPhatTrien : UserControl
{
    public static readonly DependencyProperty MoTaProperty =
        DependencyProperty.Register(nameof(MoTa), typeof(string), typeof(DangPhatTrien));
    public static readonly DependencyProperty PhuTrachProperty =
        DependencyProperty.Register(nameof(PhuTrach), typeof(string), typeof(DangPhatTrien));
    public static readonly DependencyProperty GiaiDoanProperty =
        DependencyProperty.Register(nameof(GiaiDoan), typeof(string), typeof(DangPhatTrien));

    public DangPhatTrien() => InitializeComponent();

    public string MoTa { get => (string)GetValue(MoTaProperty); set => SetValue(MoTaProperty, value); }
    public string PhuTrach { get => (string)GetValue(PhuTrachProperty); set => SetValue(PhuTrachProperty, value); }
    public string GiaiDoan { get => (string)GetValue(GiaiDoanProperty); set => SetValue(GiaiDoanProperty, value); }
}
