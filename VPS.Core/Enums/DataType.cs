namespace VPS.Core.Enums;

/// <summary>
/// PLC 寄存器数据类型定义。
/// </summary>
public enum DataType
{
    /// <summary>
    /// 16 位无符号整数。
    /// </summary>
    UInt16,

    /// <summary>
    /// 16 位有符号整数。
    /// </summary>
    Int16,

    /// <summary>
    /// 32 位无符号整数。
    /// </summary>
    UInt32,

    /// <summary>
    /// 32 位有符号整数。
    /// </summary>
    Int32,

    /// <summary>
    /// 32 位浮点数。
    /// </summary>
    Float32,

    /// <summary>
    /// 位或布尔量。
    /// </summary>
    Bool,

    /// <summary>
    /// 字符串数据。
    /// </summary>
    String
}
