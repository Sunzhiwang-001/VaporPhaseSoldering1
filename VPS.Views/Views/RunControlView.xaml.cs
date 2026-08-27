using System.Windows.Controls;
using VPS.ViewModels;

namespace VPS.Views.Views;

/// <summary>
/// 工艺运行控制页面。
/// </summary>
public partial class RunControlView : UserControl
{
    /// <summary>
    /// 默认构造函数。
    /// </summary>
    public RunControlView()
    {
        InitializeComponent();
    }

    private async void Start_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is not RunControlViewModel vm)
            return;

        try
        {
            await vm.StartAsync();
        }
        catch (OperationCanceledException)
        {
            System.Windows.MessageBox.Show("启动命令超时或被取消。当前未连接真实 PLC 时，请先在设置页启用模拟模式；如果正在连接 PLC，请检查 IP、端口、从站号和网络连接。", "启动失败", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message, "启动失败", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }

    private async void Stop_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is not RunControlViewModel vm)
            return;

        try
        {
            await vm.StopAsync();
        }
        catch (OperationCanceledException)
        {
            System.Windows.MessageBox.Show("停止命令超时或被取消。当前未连接真实 PLC 时，请先在设置页启用模拟模式；如果正在连接 PLC，请检查 IP、端口、从站号和网络连接。", "停止失败", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message, "停止失败", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }
}
