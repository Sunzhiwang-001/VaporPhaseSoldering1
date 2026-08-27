using VPS.Core.Enums;

namespace VPS.Communication.Mapping;

/// <summary>
/// 寄存器字节序转换工具。
/// </summary>
public static class ByteOrderConverter
{
    /// <summary>
    /// 按字节序对原始 ushort[] 做重排（读取时使用）。
    /// </summary>
    public static ushort[] Apply(ByteOrder order, ushort[] raw)
    {
        if (raw == null || raw.Length == 0)
            return raw ?? Array.Empty<ushort>();

        var result = new ushort[raw.Length];
        Array.Copy(raw, result, raw.Length);

        switch (order)
        {
            case ByteOrder.ABCD:
                return result;

            case ByteOrder.BADC:
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = SwapBytes(result[i]);
                }
                return result;

            case ByteOrder.CDAB:
                for (int i = 0; i < result.Length - 1; i += 2)
                {
                    (result[i], result[i + 1]) = (result[i + 1], result[i]);
                }
                return result;

            case ByteOrder.DCBA:
                for (int i = 0; i < result.Length - 1; i += 2)
                {
                    (result[i], result[i + 1]) = (result[i + 1], result[i]);
                }
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = SwapBytes(result[i]);
                }
                return result;

            default:
                return result;
        }
    }

    /// <summary>
    /// 写入时把用户顺序还原成目标顺序（Apply 的逆操作）。
    /// </summary>
    public static ushort[] ReverseApply(ByteOrder order, ushort[] raw)
    {
        if (raw == null || raw.Length == 0)
            return raw ?? Array.Empty<ushort>();

        var result = new ushort[raw.Length];
        Array.Copy(raw, result, raw.Length);

        switch (order)
        {
            case ByteOrder.ABCD:
                return result;

            case ByteOrder.BADC:
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = SwapBytes(result[i]);
                }
                return result;

            case ByteOrder.CDAB:
                for (int i = 0; i < result.Length - 1; i += 2)
                {
                    (result[i], result[i + 1]) = (result[i + 1], result[i]);
                }
                return result;

            case ByteOrder.DCBA:
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = SwapBytes(result[i]);
                }
                for (int i = 0; i < result.Length - 1; i += 2)
                {
                    (result[i], result[i + 1]) = (result[i + 1], result[i]);
                }
                return result;

            default:
                return result;
        }
    }

    /// <summary>
    /// 交换 ushort 内部高低字节。
    /// </summary>
    private static ushort SwapBytes(ushort value)
    {
        return (ushort)(((value & 0x00FF) << 8) | ((value & 0xFF00) >> 8));
    }
}
