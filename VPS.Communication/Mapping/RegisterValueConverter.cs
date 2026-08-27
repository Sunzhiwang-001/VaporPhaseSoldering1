using VPS.Core.Enums;
using VPS.Core.Models;

namespace VPS.Communication.Mapping;

/// <summary>
/// 寄存器原始值转换工具。
/// </summary>
public static class RegisterValueConverter
{
    /// <summary>
    /// 将寄存器原始数据转换为数值。
    /// </summary>
    public static double ToNumber(ushort[] rawData, int offset, RegisterField field)
    {
        if (offset < 0 || offset >= rawData.Length)
            return 0;

        // 32 位数据按高字在前组合，最终仍需以现场 PLC 字节序确认结果。
        return field.Type switch
        {
            DataType.Int16 => (short)rawData[offset] * field.Scale + field.Offset,
            DataType.UInt32 when offset + 1 < rawData.Length => (((uint)rawData[offset] << 16) | rawData[offset + 1]) * field.Scale + field.Offset,
            DataType.Int32 when offset + 1 < rawData.Length => unchecked((int)(((uint)rawData[offset] << 16) | rawData[offset + 1])) * field.Scale + field.Offset,
            DataType.Float32 when offset + 1 < rawData.Length => BitConverter.Int32BitsToSingle((int)(((uint)rawData[offset] << 16) | rawData[offset + 1])) * field.Scale + field.Offset,
            _ => rawData[offset] * field.Scale + field.Offset
        };
    }

    /// <summary>
    /// 将寄存器原始数据转换为布尔量。
    /// </summary>
    public static bool ToBool(ushort[] rawData, int offset, RegisterField field)
    {
        if (offset < 0 || offset >= rawData.Length)
            return false;

        var mask = 1 << Math.Clamp(field.BitIndex, 0, 15);
        return (rawData[offset] & mask) != 0;
    }
}
