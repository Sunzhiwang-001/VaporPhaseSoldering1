using System.Windows;
using VPS.Communication.Commands;
using Prism.DryIoc;
using Prism.Ioc;
using VPS.Communication.Modbus;
using VPS.Core.Interfaces;
using VPS.DataAccess.Database;
using VPS.Services;
using VPS.ViewModels;
using VPS.Views;
using VPS.Views.Views;

namespace VPS.Shell;

/// <summary>
/// 应用启动入口，负责依赖注入注册、主窗口创建和生命周期管理。
/// </summary>
public partial class App : PrismApplication
{
    /// <summary>
    /// 创建主窗口作为 Shell。
    /// </summary>
    protected override Window CreateShell()
    {
        var shell = Container.Resolve<MainWindow>();
        shell.DataContext = Container.Resolve<MainWindowViewModel>();
        return shell;
    }

    /// <summary>
    /// 初始化完成后执行数据库初始化、配置加载和设备启动。
    /// </summary>
    protected override async void OnInitialized()
    {
        base.OnInitialized();

        await Container.Resolve<LocalDatabase>().InitializeAsync();
        await Container.Resolve<IConfigService>().LoadAsync(CancellationToken.None);

        var deviceService = Container.Resolve<IDeviceService>();
        var trendService = Container.Resolve<ITrendService>();
        deviceService.SnapshotUpdated += (_, snapshot) => trendService.Append(snapshot);

        await deviceService.StartAsync(CancellationToken.None);
    }

    /// <summary>
    /// 注册应用所需服务、页面和 ViewModel。
    /// </summary>
    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterSingleton<ICommunicationService, Easy523ModbusCommunicationService>();
        containerRegistry.RegisterSingleton<IRunCommandQueue, RunCommandQueue>();
        containerRegistry.RegisterSingleton<IConfigService, ConfigService>();
        containerRegistry.RegisterSingleton<IAlarmService, AlarmService>();
        containerRegistry.RegisterSingleton<IDeviceService, DeviceService>();
        containerRegistry.RegisterSingleton<IRecipeService, RecipeService>();
        containerRegistry.RegisterSingleton<IRunControlService, RunControlService>();
        containerRegistry.RegisterSingleton<ITrendService, TrendService>();
        containerRegistry.RegisterSingleton<IUserService, UserService>();
        containerRegistry.RegisterInstance(new LocalDatabase(
            System.IO.Path.Combine(AppContext.BaseDirectory, "vps.db")));

        containerRegistry.Register<MainWindow>();
        containerRegistry.RegisterForNavigation<MonitoringView, MonitoringViewModel>("MonitoringView");
        containerRegistry.RegisterForNavigation<RunControlView, RunControlViewModel>("RunControlView");
        containerRegistry.RegisterForNavigation<RecipeView, RecipeViewModel>("RecipeView");
        containerRegistry.RegisterForNavigation<TrendView, TrendViewModel>("TrendView");
        containerRegistry.RegisterForNavigation<AlarmView, AlarmViewModel>("AlarmView");
        containerRegistry.RegisterForNavigation<SettingsView, SettingsViewModel>("SettingsView");

        containerRegistry.Register<MainWindowViewModel>();
        containerRegistry.Register<MonitoringViewModel>();
        containerRegistry.Register<RunControlViewModel>();
        containerRegistry.Register<RecipeViewModel>();
        containerRegistry.Register<TrendViewModel>();
        containerRegistry.Register<AlarmViewModel>();
        containerRegistry.Register<SettingsViewModel>();
    }

    /// <summary>
    /// 退出时停止设备轮询并释放资源。
    /// </summary>
    protected override async void OnExit(ExitEventArgs e)
    {
        if (Container.Resolve<IDeviceService>() is { } deviceService)
            await deviceService.StopAsync(CancellationToken.None);

        // 设备停止后再释放曲线服务，冲刷待落盘队列，避免退出时丢失采样。
        if (Container.Resolve<ITrendService>() is IAsyncDisposable trendDisposable)
            await trendDisposable.DisposeAsync();

        base.OnExit(e);
    }
}
