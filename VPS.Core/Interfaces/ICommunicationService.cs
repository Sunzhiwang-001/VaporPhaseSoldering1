using VPS.Core.Enums;
using VPS.Core.Models;

namespace VPS.Core.Interfaces;

/// <summary>
/// PLC 通信服务接口，封装连接、读取和指令下发。
/// </summary>
public interface ICommunicationService
{
    /// <summary>连接状态变更事件。</summary>
    event EventHandler<ConnectionState>? ConnectionStateChanged;
    /// <summary>当前连接状态。</summary>
    ConnectionState State { get; }
    /// <summary>按指定通信参数建立连接。</summary>
    Task ConnectAsync(CommunicationOptions options, CancellationToken cancellationToken);
    /// <summary>主动断开连接。</summary>
    Task DisconnectAsync(CancellationToken cancellationToken);
    /// <summary>
    /// 运行时强制更新通信层内部的自动重连开关（确保通信层与 UI 配置一致）。
    /// </summary>
    void SetAutoReconnect(bool enabled);
    /// <summary>读取设备快照。</summary>
    Task<DeviceSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken);
    /// <summary>下发运行控制命令。</summary>
    Task WriteCommandAsync(RunCommandType command, CancellationToken cancellationToken);
    /// <summary>向指定线圈地址写入单个输出位。</summary>
    Task WriteOutputAsync(ushort coilAddress, bool value, CancellationToken cancellationToken);
    /// <summary>读取保持寄存器。</summary>
    Task<ushort[]> ReadHoldingRegistersAsync(ushort startAddress, ushort count, CancellationToken cancellationToken);
    /// <summary>写入单个保持寄存器。</summary>
    Task WriteHoldingRegisterAsync(ushort address, ushort value, CancellationToken cancellationToken);
    /// <summary>写入多个保持寄存器。</summary>
    Task WriteHoldingRegistersAsync(ushort address, ushort[] values, CancellationToken cancellationToken);
}
