using SQLite;

namespace VPS.Core.Models;

/// <summary>
/// 批次信息，用于记录单次工艺运行与配方的关联。
/// </summary>
public sealed class BatchInfo
{
    /// <summary>批次主键。</summary>
    [PrimaryKey, AutoIncrement]
    public long Id { get; set; }
    /// <summary>批次号。</summary>
    public string BatchNo { get; set; } = string.Empty;
    /// <summary>配方名称。</summary>
    public string RecipeName { get; set; } = string.Empty;
    /// <summary>开始时间。</summary>
    public DateTime StartedAt { get; set; }
    /// <summary>结束时间。所有终态（Finished/Failed/Aborted）都填此处，配合 Status 区分类型。</summary>
    public DateTime? FinishedAt { get; set; }
    /// <summary>批次状态。默认 Running；终态由调用方决定，启动清理僵尸批次时标 Aborted。</summary>
    [Indexed]
    public BatchStatus Status { get; set; } = BatchStatus.Running;
}
