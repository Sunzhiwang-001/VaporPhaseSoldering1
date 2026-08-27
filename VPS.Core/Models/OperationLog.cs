using SQLite;

namespace VPS.Core.Models;

/// <summary>
/// 操作日志，记录用户关键操作及其明细。
/// </summary>
public sealed class OperationLog
{
    /// <summary>日志编号。</summary>
    [PrimaryKey, AutoIncrement]
    public long Id { get; set; }
    /// <summary>操作时间。</summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;
    /// <summary>操作用户。</summary>
    public string UserName { get; set; } = string.Empty;
    /// <summary>操作名称。</summary>
    public string Operation { get; set; } = string.Empty;
    /// <summary>操作详情。</summary>
    public string Detail { get; set; } = string.Empty;
}
