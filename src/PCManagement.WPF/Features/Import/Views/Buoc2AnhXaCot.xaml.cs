using System.Windows.Controls;
using PCManagement.WPF.Features.Import.ViewModels;

namespace PCManagement.WPF.Features.Import.Views;

public partial class Buoc2AnhXaCot : UserControl
{
    public Buoc2AnhXaCot() => InitializeComponent();

    /// <summary>
    /// Thuần giao diện: DataTable dùng tên cột C0, C1… (tên thật như "Giá (VNĐ)" có dấu ngoặc làm hỏng binding),
    /// nên đổi tiêu đề cột hiển thị về tên thật trong file.
    /// </summary>
    private void LuoiMau_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (DataContext is ImportWizardViewModel vm && int.TryParse(e.PropertyName.AsSpan(1), out var i) && i < vm.TieuDeMau.Count)
            e.Column.Header = vm.TieuDeMau[i];
    }
}
