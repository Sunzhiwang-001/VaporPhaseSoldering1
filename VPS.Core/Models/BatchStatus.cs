namespace VPS.Core.Models;

/// <summary>
/// 批次运行状态。用整数存储以提升 SQLite 索引与查询效率。
/// </summary>
public enum BatchStatus
{
    /// <summary>运行中：批次已创建尚未结束。</summary>
    Running = 0,
    /// <summary>正常结束：工艺按预期停止。</summary>
    Finished = 1,
    /// <summary>失败：启动或运行中命令下发失败，被显式标记结束。</summary>
    Failed = 2,
    /// <summary>中断：断电、强退或异常退出后由启动清理逻辑标记。</summary>
    Aborted = 3
}
