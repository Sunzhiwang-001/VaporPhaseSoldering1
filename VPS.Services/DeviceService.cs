using System.Diagnostics;
using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.Services;

/// <summary>
/// 设备服务，负责连接 PLC、周期采集设备快照并触发报警评估。
/// </summary>
public sealed class DeviceService : IDeviceService
{
    private readonly ICommunicationService _communicationService;
    private readonly IConfigService _configService;
    private readonly IAlarmService _alarmService;
    private CancellationTokenSource? _loopTokenSource;

    /// <summary>
    /// 初始化设备服务依赖。
    /// </summary>
    public DeviceService(ICommunicationService communicationService, IConfigService configService, IAlarmService alarmService)
    {
        _communicationService = communicationService;
        _configService = configService;
        _alarmService = alarmService;
    }

    /// <summary>
    /// 设备快照更新事件。
    /// </summary>
    public event EventHandler<DeviceSnapshot>? SnapshotUpdated;

    /// <summary>
    /// 当前最新设备快照。
    /// </summary>
    public DeviceSnapshot Current { get; private set; } = new();

    /// <summary>
    /// 启动通信连接和后台轮询任务。
    /// </summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _communicationService.ConnectAsync(_configService.Communication, cancellationToken);
        }
        catch when (!cancellationToken.IsCancellationRequested)
        {
            // 连接失败不阻断启动，PollLoopAsync 会通过 EnsureConnectedAsync 自动重连
        }
        _loopTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _ = Task.Run(() => PollLoopAsync(_loopTokenSource.Token), _loopTokenSource.Token);
    }

    /// <summary>
    /// 停止后台轮询并断开 PLC 通信。
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _loopTokenSource?.Cancel();
        await _communicationService.DisconnectAsync(cancellationToken);
    }

    private async Task PollLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                Current = await _communicationService.ReadSnapshotAsync(cancellationToken);
                Debug.WriteLine($"[PollLoop] 读取成功: T1={Current.TemperatureZones.FirstOrDefault()?.ActualTemperature:F1}°C, State={Current.RunState}");
                await _alarmService.EvaluateAsync(Current, cancellationToken);
                SnapshotUpdated?.Invoke(this, Current);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                Debug.WriteLine($"[PollLoop] 读取失败: {ex.GetType().Name}: {ex.Message}");
                Current = new DeviceSnapshot
                {
                    Timestamp = DateTime.Now,
                    RunState = Core.Enums.DeviceRunState.Offline
                };
                SnapshotUpdated?.Invoke(this, Current);
            }

            await Task.Delay(_configService.Communication.PollIntervalMs, cancellationToken);
        }
    }
}
