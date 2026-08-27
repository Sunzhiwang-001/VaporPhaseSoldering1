namespace VPS.Core.Models;

/// <summary>
/// 寄存器点位信息，用于设置页展示和点表配置。
/// </summary>
public sealed class RegisterPoint
{
    /// <summary>点位键名。</summary>
    public string Key { get; set; } = string.Empty;
    /// <summary>寄存器地址。</summary>
    public ushort Address { get; set; }
    /// <summary>寄存器长度。</summary>
    public ushort Length { get; set; } = 1;
    /// <summary>缩放系数。</summary>
    public double Scale { get; set; } = 1;
    /// <summary>单位。</summary>
    public string Unit { get; set; } = string.Empty;
}
