using System.Diagnostics;
using VPS.Core.Enums;
using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.Services;

/// <summary>
/// 运行控制服务，负责把启动、停止等动作转换为顺序下发的 PLC 命令，并联动批次上下文与失败回滚。
/// </summary>
public sealed class RunControlService : IRunControlService
{
    private readonly IRunCommandQueue _commandQueue;
    private readonly ICommunicationService _communicationService;
    private readonly IConfigService _configService;
    private readonly ITrendService _trendService;

    /// <summary>
    /// 初始化运行控制服务。
    /// </summary>
    public RunControlService(
        IRunCommandQueue commandQueue,
        ICommunicationService communicationService,
        IConfigService configService,
        ITrendService trendService)
    {
        _commandQueue = commandQueue;
        _communicationService = communicationService;
        _configService = configService;
        _trendService = trendService;
    }

    /// <summary>
    /// 上位机记录的当前运行状态。
    /// </summary>
    public DeviceRunState CurrentState { get; private set; } = DeviceRunState.Idle;

    /// <summary>
    /// 下发单个运行控制命令（Pause/Reset/Jog/Step 等单步命令，不联动批次上下文）。
    /// </summary>
    public async Task SendAsync(RunCommandType command, CancellationToken cancellationToken)
        => await _commandQueue.EnqueueAsync(command, cancellationToken);

    /// <summary>
    /// 按指定配方启动工艺：先开批次上下文再串行下发 Start 命令，下发失败则回滚批次为 Failed。
    /// </summary>
    public async Task StartRecipeAsync(Recipe recipe, CancellationToken cancellationToken)
    {
        // 1. 先开批次：建 BatchInfo、置 TrendService 批次上下文，后续 Append 自动入待落盘队列。
        var batchNo = await _trendService.StartBatchAsync(recipe.Name, cancellationToken);

        // 2. 切运行态，便于 UI 与守护逻辑依据 CurrentState 调度。
        CurrentState = DeviceRunState.Running;
        Debug.WriteLine($"[RunControl] 工艺启动：BatchNo={batchNo}，Recipe={recipe.Name}");

        // 3. 串行下发 Start 命令；PLC 写入失败时回滚批次，避免出现无曲线的空批次。
        try
        {
            await _commandQueue.EnqueueAsync(RunCommandType.Start, cancellationToken);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[RunControl] 启动命令下发失败，回滚批次 {batchNo}: {ex.GetType().Name}: {ex.Message}");
            CurrentState = DeviceRunState.FaultStopped;
            // 回滚使用 CancellationToken.None，确保即使原令牌已取消也能完成批次收尾。
            try
            {
                await _trendService.EndBatchAsync(BatchStatus.Failed, CancellationToken.None);
            }
            catch (Exception rollbackEx)
            {
                Debug.WriteLine($"[RunControl] 批次回滚失败 {batchNo}: {rollbackEx.GetType().Name}: {rollbackEx.Message}");
            }
            throw;
        }
    }

    /// <summary>
    /// 停止当前工艺：串行下发 Stop 命令并结束批次为 Finished，下发失败则记为 Failed。
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _commandQueue.EnqueueAsync(RunCommandType.Stop, cancellationToken);
            await _trendService.EndBatchAsync(BatchStatus.Finished, cancellationToken);
            CurrentState = DeviceRunState.Idle;
            Debug.WriteLine("[RunControl] 工艺正常停止，批次已收尾");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[RunControl] 停止命令下发失败，批次记为 Failed: {ex.GetType().Name}: {ex.Message}");
            CurrentState = DeviceRunState.FaultStopped;
            try
            {
                await _trendService.EndBatchAsync(BatchStatus.Failed, CancellationToken.None);
            }
            catch (Exception rollbackEx)
            {
                Debug.WriteLine($"[RunControl] 异常停止批次回滚失败: {rollbackEx.GetType().Name}: {rollbackEx.Message}");
            }
            throw;
        }
    }

    /// <summary>
    /// 控制 PLC OUT 指示灯。
    /// </summary>
    public Task SetOutIndicatorAsync(bool on, CancellationToken cancellationToken)
        => _communicationService.WriteOutputAsync(_configService.Communication.OutIndicatorCoilAddress, on, cancellationToken);
}
