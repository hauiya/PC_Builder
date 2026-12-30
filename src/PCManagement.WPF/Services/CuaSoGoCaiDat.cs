using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using PCManagement.WPF.Shell;

namespace PCManagement.WPF.Services;

/// <summary>Mở cửa sổ gỡ cài đặt, từ Cài đặt hoặc từ màn Kết nối (máy nhân viên không có Cài đặt).</summary>
public class CuaSoGoCaiDat(IServiceProvider services)
{
    public void Mo()
    {
        var w = services.GetRequiredService<GoCaiDatWindow>();
        w.Owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive && x != w);
        w.ShowDialog();
    }
}
