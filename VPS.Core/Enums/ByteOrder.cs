namespace VPS.Core.Enums;

/// <summary>
/// 寄存器字节序。
/// </summary>
public enum ByteOrder
{
    /// <summary>
    /// 原始顺序：word0={AB}, word1={CD}。
    /// </summary>
    ABCD,

    /// <summary>
    /// 每个寄存器内部字节交换：word0={BA}, word1={DC}。
    /// </summary>
    BADC,

    /// <summary>
    /// 寄存器整体交换：word0={CD}, word1={AB}。
    /// </summary>
    CDAB,

    /// <summary>
    /// 寄存器交换+内部字节交换：word0={DC}, word1={BA}。
    /// </summary>
    DCBA
}
