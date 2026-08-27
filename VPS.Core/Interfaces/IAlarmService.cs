using VPS.Core.Models;

namespace VPS.Core.Interfaces;

/// <summary>
/// 报警服务接口，负责报警触发、查询与确认。
/// </summary>
public interface IAlarmService
{
    /// <summary>报警触发事件。</summary>
    event EventHandler<AlarmRecord>? AlarmRaised;
    /// <summary>当前活动报警列表。</summary>
    IReadOnlyList<AlarmRecord> ActiveAlarms { get; }
    /// <summary>根据当前设备快照评估报警状态。</summary>
    Task EvaluateAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken);
    /// <summary>查询指定时间范围内的报警记录。</summary>
    Task<IReadOnlyList<AlarmRecord>> QueryAsync(DateTime start, DateTime end, CancellationToken cancellationToken);
    /// <summary>确认指定报警代码。</summary>
    Task AcknowledgeAsync(string code, CancellationToken cancellationToken);
}
