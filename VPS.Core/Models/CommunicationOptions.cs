using VPS.Core.Enums;

namespace VPS.Core.Models;

/// <summary>
/// 通信配置，描述上位机连接汇川 Easy523 PLC 所需参数。
/// </summary>
public sealed class CommunicationOptions
{
    /// <summary>PLC 厂商。</summary>
    public string PlcVendor { get; set; } = "Inovance";
    /// <summary>PLC 型号。</summary>
    public string PlcModel { get; set; } = "Easy523";
    /// <summary>通信协议。</summary>
    public string Protocol { get; set; } = "ModbusTcp";
    /// <summary>PLC IP 地址。</summary>
    public string IpAddress { get; set; } = "127.0.0.1";
    /// <summary>PLC Modbus-TCP 端口。</summary>
    public int Port { get; set; } = 502;
    /// <summary>Modbus 从站号。</summary>
    public byte SlaveId { get; set; } = 1;
    /// <summary>采样周期，单位毫秒。</summary>
    public int PollIntervalMs { get; set; } = 500;
    /// <summary>通信超时时间，单位毫秒。</summary>
    public int TimeoutMs { get; set; } = 2000;
    /// <summary>连接超时时间，单位毫秒。</summary>
    public int ConnectTimeoutMs { get; set; } = 3000;
    /// <summary>接收超时时间，单位毫秒。</summary>
    public int ReceiveTimeoutMs { get; set; } = 3000;
    /// <summary>是否自动重连。</summary>
    public bool AutoReconnect { get; set; } = true;
    /// <summary>寄存器字节序。</summary>
    public ByteOrder ByteOrder { get; set; } = ByteOrder.ABCD;
    /// <summary>断线重连间隔，单位毫秒。</summary>
    public int ReconnectIntervalMs { get; set; } = 3000;
    /// <summary>是否启用模拟数据模式。</summary>
    public bool UseSimulation { get; set; } = true;
    /// <summary>一号温区寄存器地址。</summary>
    public ushort TemperatureZone1Address { get; set; } = 0;
    /// <summary>二号温区寄存器地址。</summary>
    public ushort TemperatureZone2Address { get; set; } = 2;
    /// <summary>真空压力寄存器地址。</summary>
    public ushort VacuumPressureAddress { get; set; } = 4;
    /// <summary>运行状态寄存器地址。</summary>
    public ushort RunStateAddress { get; set; } = 10;
    /// <summary>工艺秒数寄存器地址。</summary>
    public ushort ProcessSecondsAddress { get; set; } = 11;
    /// <summary>温度缩放系数。</summary>
    public double TemperatureScale { get; set; } = 0.1;
    /// <summary>压力缩放系数。</summary>
    public double PressureScale { get; set; } = 1.0;
    /// <summary>OUT 指示灯对应的线圈地址，默认 Y0。</summary>
    public ushort OutIndicatorCoilAddress { get; set; } = 64512;
    /// <summary>启动工艺命令写入的保持寄存器地址（Pending：需 PLC 工程师确认点表）。</summary>
    public ushort StartCommandAddress { get; set; } = 100;
    /// <summary>启动工艺命令写入的寄存器值。</summary>
    public ushort StartCommandValue { get; set; } = 1;
    /// <summary>停止工艺命令写入的保持寄存器地址（Pending：需 PLC 工程师确认点表）。</summary>
    public ushort StopCommandAddress { get; set; } = 101;
    /// <summary>停止工艺命令写入的寄存器值。</summary>
    public ushort StopCommandValue { get; set; } = 1;
    /// <summary>复位命令写入的保持寄存器地址（Pending：需 PLC 工程师确认点表）。</summary>
    public ushort ResetCommandAddress { get; set; } = 102;
    /// <summary>复位命令写入的寄存器值。</summary>
    public ushort ResetCommandValue { get; set; } = 1;
}
