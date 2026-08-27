using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using VPS.ViewModels;

namespace VPS.Views.Views;

/// <summary>
/// 设置页面。
/// </summary>
public partial class SettingsView : UserControl
{
    /// <summary>
    /// 默认构造函数。
    /// </summary>
    public SettingsView()
    {
        InitializeComponent();
    }

    private async void OutOn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await SetOutIndicatorAsync(true);
            if (DataContext is SettingsViewModel vm)
                MessageBox.Show(
                    $"点亮成功！\n写入地址：{vm.CoilTestAddress}（0x{vm.CoilTestAddress:X4}）\n写入值：ON (1)\n\n详细信息请查看下方「单数读取区」大白框。",
                    "点亮输出 成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "点亮输出 失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void OutOff_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await SetOutIndicatorAsync(false);
            if (DataContext is SettingsViewModel vm)
                MessageBox.Show(
                    $"关闭成功！\n写入地址：{vm.CoilTestAddress}（0x{vm.CoilTestAddress:X4}）\n写入值：OFF (0)\n\n详细信息请查看下方「单数读取区」大白框。",
                    "关闭输出 成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "关闭输出 失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel vm)
        {
            MessageBox.Show("页面尚未初始化完成，请稍候再试或切换页面后返回。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            await vm.ConnectCommandAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "连接失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void Disconnect_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel vm)
        {
            MessageBox.Show("页面尚未初始化完成，请稍候再试或切换页面后返回。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            await vm.DisconnectCommandAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "断开失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ReadTest_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel vm)
        {
            MessageBox.Show("页面尚未初始化完成，请稍候再试或切换页面后返回。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            await vm.ReadTestCommandAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "读取测试失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void WriteTest_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel vm)
        {
            MessageBox.Show("页面尚未初始化完成，请稍候再试或切换页面后返回。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            await vm.WriteTestCommandAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "写入测试失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel vm)
        {
            MessageBox.Show("页面尚未初始化完成，请稍候再试或切换页面后返回。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            await vm.SaveCommandAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void CoilWrite_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel vm)
        {
            MessageBox.Show("页面未初始化完成。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            await vm.CoilWriteTestAsync(CancellationToken.None);
            MessageBox.Show(
                $"线圈写入成功！\n写入地址：{vm.CoilTestAddress}（0x{vm.CoilTestAddress:X4}）\n写入值：{(vm.CoilTestValue ? "ON (1)" : "OFF (0)")}\n\n详细信息请查看下方「单数读取区」大白框。",
                "写入线圈 成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            if (ex is not OperationCanceledException)
                MessageBox.Show(ex.Message, "写入线圈 失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void ParamRead_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel vm)
        {
            MessageBox.Show("页面未初始化完成。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try { await vm.ParamReadTestAsync(CancellationToken.None); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "参数读取失败", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private async Task SetOutIndicatorAsync(bool on)
    {
        if (DataContext is not SettingsViewModel vm)
        {
            MessageBox.Show("页面尚未初始化完成，请稍候再试或切换页面后返回。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            await vm.SetOutIndicatorAsync(on, CancellationToken.None);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "PLC 输出测试失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

/// <summary>
/// Bool -> Green/Red Brush 转换器。
/// </summary>
public sealed class BoolToGreenRedConverter : IValueConverter
{
    private static readonly Brush Green = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#16A34A"));
    private static readonly Brush Red = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b && b)
            return Green;
        return Red;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
