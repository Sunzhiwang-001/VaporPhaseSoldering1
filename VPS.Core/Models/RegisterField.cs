using VPS.Core.Enums;

namespace VPS.Core.Models;

/// <summary>
/// 寄存器字段定义，用于描述业务字段与 PLC 寄存器之间的映射关系。
/// </summary>
public sealed class RegisterField
{
    /// <summary>字段名称。</summary>
    public string FieldName { get; set; } = string.Empty;
    /// <summary>寄存器地址。</summary>
    public ushort Address { get; set; }
    /// <summary>寄存器数据类型。</summary>
    public DataType Type { get; set; }
    /// <summary>缩放系数。</summary>
    public double Scale { get; set; } = 1.0;
    /// <summary>偏移量。</summary>
    public double Offset { get; set; }
    /// <summary>布尔量所在位号。</summary>
    public int BitIndex { get; set; }
}
