namespace VPS.Core.Models;

/// <summary>
/// PLC 轮询分组，描述一组连续寄存器的读取范围和周期。
/// </summary>
public sealed class PollGroup
{
    /// <summary>分组名称。</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>起始寄存器地址。</summary>
    public ushort StartAddress { get; set; }
    /// <summary>读取寄存器数量。</summary>
    public ushort Count { get; set; }
    /// <summary>轮询周期，单位毫秒。</summary>
    public int PollIntervalMs { get; set; } = 500;
}
