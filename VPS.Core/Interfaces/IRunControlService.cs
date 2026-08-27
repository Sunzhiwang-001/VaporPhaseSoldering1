using VPS.Core.Enums;
using VPS.Core.Models;

namespace VPS.Core.Interfaces;

/// <summary>
/// 运行控制服务接口，封装工艺启动、暂停、停止、复位和点动命令。
/// </summary>
public interface IRunControlService
{
    /// <summary>当前运行状态。</summary>
    DeviceRunState CurrentState { get; }
    /// <summary>下发单个运行控制命令。</summary>
    Task SendAsync(RunCommandType command, CancellationToken cancellationToken);
    /// <summary>按指定配方启动工艺：开启批次上下文并串行下发 Start 命令，失败时回滚批次。</summary>
    Task StartRecipeAsync(Recipe recipe, CancellationToken cancellationToken);
    /// <summary>停止当前工艺：串行下发 Stop 命令并结束批次。</summary>
    Task StopAsync(CancellationToken cancellationToken);
    /// <summary>控制 PLC 的 OUT 指示灯。</summary>
    Task SetOutIndicatorAsync(bool on, CancellationToken cancellationToken);
}
