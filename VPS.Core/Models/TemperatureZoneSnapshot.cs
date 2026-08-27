namespace VPS.Core.Models;

/// <summary>
/// 单个温区的实时温度快照。
/// </summary>
public sealed class TemperatureZoneSnapshot
{
    /// <summary>温区编号。</summary>
    public int ZoneNo { get; set; }
    /// <summary>实际温度。</summary>
    public double ActualTemperature { get; set; }
    /// <summary>目标温度。</summary>
    public double TargetTemperature { get; set; }
}
