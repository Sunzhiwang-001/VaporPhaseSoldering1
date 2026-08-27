using VPS.Core.Models;

namespace VPS.Core.Interfaces;

/// <summary>
/// 设备服务接口，负责后台采集和设备快照分发。
/// </summary>
public interface IDeviceService
{
    /// <summary>设备快照更新事件。</summary>
    event EventHandler<DeviceSnapshot>? SnapshotUpdated;
    /// <summary>当前设备快照。</summary>
    DeviceSnapshot Current { get; }
    /// <summary>启动设备采集。</summary>
    Task StartAsync(CancellationToken cancellationToken);
    /// <summary>停止设备采集。</summary>
    Task StopAsync(CancellationToken cancellationToken);
}
