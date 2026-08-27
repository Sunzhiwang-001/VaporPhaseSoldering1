using VPS.Core.Enums;

namespace VPS.Core.Models;

/// <summary>
/// 设备实时快照，承载一次 PLC 采集后的完整设备状态。
/// </summary>
public sealed class DeviceSnapshot
{
    /// <summary>采集时间。</summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;
    /// <summary>运行状态。</summary>
    public DeviceRunState RunState { get; set; } = DeviceRunState.Offline;
    /// <summary>平台位置。</summary>
    public double PlatformPosition { get; set; }
    /// <summary>液位。</summary>
    public double LiquidLevel { get; set; }
    /// <summary>水流量。</summary>
    public double WaterFlow { get; set; }
    /// <summary>真空压力。</summary>
    public double VacuumPressure { get; set; }
    /// <summary>温升速率。</summary>
    public double TemperatureRate { get; set; }
    /// <summary>舱门是否关闭。</summary>
    public bool DoorClosed { get; set; }
    /// <summary>加热是否开启。</summary>
    public bool HeaterOn { get; set; }
    /// <summary>泵是否开启。</summary>
    public bool PumpOn { get; set; }
    /// <summary>阀门是否打开。</summary>
    public bool ValveOpen { get; set; }
    /// <summary>工艺已运行时间。</summary>
    public TimeSpan ProcessElapsed { get; set; }
    /// <summary>温区实时数据集合。</summary>
    public IReadOnlyList<TemperatureZoneSnapshot> TemperatureZones { get; set; } = [];
}
