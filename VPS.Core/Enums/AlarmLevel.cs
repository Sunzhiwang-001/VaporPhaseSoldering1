namespace VPS.Core.Enums;

/// <summary>
/// 报警等级，用于区分提示性预警和需要停机联锁的故障。
/// </summary>
public enum AlarmLevel
{
    /// <summary>
    /// 预警级报警，提示操作员关注但不一定立即停机。
    /// </summary>
    Warning = 1,

    /// <summary>
    /// 故障停机级报警，应触发设备停机或联锁处理。
    /// </summary>
    FaultStop = 2
}
