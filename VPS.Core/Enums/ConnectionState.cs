namespace VPS.Core.Enums;

/// <summary>
/// PLC 通信连接状态。
/// </summary>
public enum ConnectionState
{
    /// <summary>
    /// 未连接。
    /// </summary>
    Disconnected,

    /// <summary>
    /// 正在建立连接。
    /// </summary>
    Connecting,

    /// <summary>
    /// 已连接并可进行读写。
    /// </summary>
    Connected,

    /// <summary>
    /// 连接中断后正在重连。
    /// </summary>
    Reconnecting,

    /// <summary>
    /// 通信发生故障。
    /// </summary>
    Faulted
}
