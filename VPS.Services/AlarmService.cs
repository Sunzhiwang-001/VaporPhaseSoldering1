using VPS.Core.Enums;
using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.Services;

/// <summary>
/// 报警服务，负责根据设备快照生成当前活动报警。
/// </summary>
public sealed class AlarmService : IAlarmService
{
    private readonly List<AlarmRecord> _activeAlarms = [];

    /// <summary>
    /// 新报警产生时触发。
    /// </summary>
    public event EventHandler<AlarmRecord>? AlarmRaised;

    /// <summary>
    /// 当前未清除的活动报警列表。
    /// </summary>
    public IReadOnlyList<AlarmRecord> ActiveAlarms => _activeAlarms.ToList();

    /// <summary>
    /// 根据最新设备状态评估报警条件。
    /// </summary>
    public Task EvaluateAsync(DeviceSnapshot snapshot, CancellationToken cancellationToken)
    {
        if (!snapshot.DoorClosed)
            RaiseOnce("DoorOpen", "Chamber door is open.", AlarmLevel.Warning);

        if (snapshot.LiquidLevel <= 10)
            RaiseOnce("LiquidLow", "Liquid level is too low.", AlarmLevel.FaultStop);

        return Task.CompletedTask;
    }

    /// <summary>
    /// 查询指定时间范围内的历史报警记录。
    /// </summary>
    public Task<IReadOnlyList<AlarmRecord>> QueryAsync(DateTime start, DateTime end, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<AlarmRecord>>([]);

    /// <summary>
    /// 确认指定编码的活动报警。
    /// </summary>
    public Task AcknowledgeAsync(string code, CancellationToken cancellationToken)
    {
        foreach (var alarm in _activeAlarms.Where(x => x.Code == code))
            alarm.Acknowledged = true;

        return Task.CompletedTask;
    }

    private void RaiseOnce(string code, string message, AlarmLevel level)
    {
        // 同一报警编码只保留一条活动记录，避免轮询周期内重复刷屏。
        if (_activeAlarms.Any(x => x.Code == code))
            return;

        var record = new AlarmRecord { Code = code, Message = message, Level = level };
        _activeAlarms.Add(record);
        AlarmRaised?.Invoke(this, record);
    }
}
