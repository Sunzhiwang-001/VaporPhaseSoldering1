using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.ViewModels;

/// <summary>
/// 实时监控页面 ViewModel。
/// </summary>
public sealed class MonitoringViewModel : ViewModelBase
{
    private readonly SynchronizationContext? _uiContext;
    private DeviceSnapshot _current = new();

    /// <summary>
    /// 订阅设备快照更新事件，驱动界面实时刷新。
    /// </summary>
    public MonitoringViewModel(IDeviceService deviceService)
    {
        _uiContext = SynchronizationContext.Current;

        deviceService.SnapshotUpdated += (_, snapshot) =>
        {
            if (_uiContext is null)
            {
                Current = snapshot;
                return;
            }
            _uiContext.Post(_ => Current = snapshot, null);
        };
    }

    /// <summary>
    /// 当前设备快照。
    /// </summary>
    public DeviceSnapshot Current
    {
        get => _current;
        private set => SetProperty(ref _current, value);
    }
}
