namespace VPS.Core.Enums;

/// <summary>
/// 设备运行状态。
/// </summary>
public enum DeviceRunState
{
    /// <summary>
    /// 离线或无有效状态。
    /// </summary>
    Offline,

    /// <summary>
    /// 空闲待机。
    /// </summary>
    Idle,

    /// <summary>
    /// 已准备好运行。
    /// </summary>
    Ready,

    /// <summary>
    /// 工艺正在运行。
    /// </summary>
    Running,

    /// <summary>
    /// 工艺暂停。
    /// </summary>
    Paused,

    /// <summary>
    /// 正在停止。
    /// </summary>
    Stopping,

    /// <summary>
    /// 故障停机。
    /// </summary>
    FaultStopped,

    /// <summary>
    /// 维护或调试状态。
    /// </summary>
    Maintenance
}
