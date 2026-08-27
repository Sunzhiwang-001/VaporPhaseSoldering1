using SQLite;

namespace VPS.Core.Models;

/// <summary>
/// 温度采样点，用于实时曲线和历史批次曲线。
/// </summary>
public sealed class TemperatureSample
{
    /// <summary>采样主键。</summary>
    [PrimaryKey, AutoIncrement]
    public long Id { get; set; }
    /// <summary>批次号。</summary>
    public string BatchNo { get; set; } = string.Empty;
    /// <summary>采样时间。</summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;
    /// <summary>温区编号。</summary>
    public int ZoneNo { get; set; }
    /// <summary>实际温度。</summary>
    public double ActualTemperature { get; set; }
    /// <summary>目标温度。</summary>
    public double TargetTemperature { get; set; }
}
