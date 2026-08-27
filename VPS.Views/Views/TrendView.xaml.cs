using System.Windows.Controls;
using Microsoft.Win32;
using VPS.ViewModels;

namespace VPS.Views.Views;

/// <summary>
/// 曲线趋势页面。
/// </summary>
public partial class TrendView : UserControl
{
    /// <summary>
    /// 默认构造函数。
    /// </summary>
    public TrendView()
    {
        InitializeComponent();
    }

    private async void TrendView_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is TrendViewModel vm)
            await vm.LoadBatchListAsync();
    }

    private async void GenerateTestBatch_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is not TrendViewModel vm)
            return;

        try
        {
            await vm.GenerateTestBatchAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message, "生成测试批次失败", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private void Realtime_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is TrendViewModel vm)
            vm.ShowRealtime();
    }

    private async void History_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is TrendViewModel vm)
            await vm.ShowHistoryAsync();
    }

    private async void Export_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is not TrendViewModel vm)
            return;

        if (vm.SelectedBatch is null)
        {
            System.Windows.MessageBox.Show("请先选择要导出的历史批次。", "导出数据", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "导出历史曲线数据",
            Filter = "CSV 文件|*.csv",
            FileName = $"{vm.SelectedBatch.BatchNo}.csv"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            await vm.ExportSelectedBatchAsync(dialog.FileName);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message, "导出数据失败", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }
}
