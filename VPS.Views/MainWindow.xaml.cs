using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Prism.Navigation.Regions;

namespace VPS.Views;

/// <summary>
/// 主窗口代码后置，负责页面切换和曲线导出等壳层交互。
/// </summary>
public partial class MainWindow : Window
{
    private readonly IRegionManager? _regionManager;

    /// <summary>
    /// 默认构造函数。
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 注入区域管理器后创建主窗口。
    /// </summary>
    public MainWindow(IRegionManager regionManager) : this()
    {
        _regionManager = regionManager;
    }

    /// <summary>
    /// 导出当前曲线截图为 PNG。
    /// </summary>
    private void ExportPlot_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "导出曲线截图",
            Filter = "PNG 图片|*.png",
            FileName = $"工艺曲线_{DateTime.Now:yyyyMMdd_HHmmss}.png"
        };

        if (dialog.ShowDialog(this) != true)
            return;

        var width = Math.Max(1, (int)ProcessPlot.ActualWidth);
        var height = Math.Max(1, (int)ProcessPlot.ActualHeight);
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(ProcessPlot);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        using var stream = File.Create(dialog.FileName);
        encoder.Save(stream);
    }

    /// <summary>
    /// 切换主窗口内的导航页面。
    /// </summary>
    private void NavigateButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string targetView } || string.IsNullOrWhiteSpace(targetView))
            return;

        if (targetView == "Overview")
        {
            PageHostLayer.Visibility = Visibility.Collapsed;
            return;
        }

        PageHostLayer.Visibility = Visibility.Visible;
        _regionManager?.RequestNavigate("MainContentRegion", targetView);
    }
}
