using SQLite;
using VPS.Core.Enums;

namespace VPS.Core.Models;

/// <summary>
/// 报警记录，描述一次预警或故障停机事件。
/// </summary>
public sealed class AlarmRecord
{
    /// <summary>
    /// 报警记录主键。
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public long Id { get; set; }

    /// <summary>
    /// 报警编码。
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// 报警描述。
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// 报警等级。
    /// </summary>
    public AlarmLevel Level { get; set; }

    /// <summary>
    /// 报警触发时间。
    /// </summary>
    public DateTime TriggeredAt { get; set; } = DateTime.Now;

    /// <summary>
    /// 报警清除时间。
    /// </summary>
    public DateTime? ClearedAt { get; set; }

    /// <summary>
    /// 是否已经人工确认。
    /// </summary>
    public bool Acknowledged { get; set; }
}
