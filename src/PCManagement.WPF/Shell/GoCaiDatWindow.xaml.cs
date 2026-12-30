using System.Windows;

namespace PCManagement.WPF.Shell;

public partial class GoCaiDatWindow : Window
{
    public GoCaiDatWindow(GoCaiDatViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        Loaded += async (_, _) => await vm.MoAsync();
    }
}
