using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.ViewModels;

/// <summary>
/// 报警页面 ViewModel。
/// </summary>
public sealed class AlarmViewModel : ViewModelBase
{
    private readonly IAlarmService _alarmService;

    /// <summary>
    /// 初始化报警页面数据源。
    /// </summary>
    public AlarmViewModel(IAlarmService alarmService)
    {
        _alarmService = alarmService;
    }

    /// <summary>
    /// 当前活动报警列表。
    /// </summary>
    public IReadOnlyList<AlarmRecord> ActiveAlarms => _alarmService.ActiveAlarms;
}
