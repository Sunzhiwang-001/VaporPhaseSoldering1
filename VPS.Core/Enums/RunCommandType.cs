namespace VPS.Core.Enums;

/// <summary>
/// 上位机可下发给 PLC 的运行控制命令类型。
/// </summary>
public enum RunCommandType
{
    /// <summary>
    /// 启动工艺。
    /// </summary>
    Start,

    /// <summary>
    /// 暂停工艺。
    /// </summary>
    Pause,

    /// <summary>
    /// 停止工艺。
    /// </summary>
    Stop,

    /// <summary>
    /// 复位设备或故障。
    /// </summary>
    Reset,

    /// <summary>
    /// 平台向上点动。
    /// </summary>
    JogUp,

    /// <summary>
    /// 平台向下点动。
    /// </summary>
    JogDown,

    /// <summary>
    /// 单步执行下一步。
    /// </summary>
    StepNext
}
