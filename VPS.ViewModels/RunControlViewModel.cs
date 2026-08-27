using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.ViewModels;

/// <summary>
/// 运行控制页面 ViewModel。
/// </summary>
public sealed class RunControlViewModel : ViewModelBase
{
    /// <summary>
    /// 初始化运行控制服务引用。
    /// </summary>
    public RunControlViewModel(IRunControlService runControlService)
    {
        RunControlService = runControlService;
    }

    /// <summary>
    /// 运行控制服务实例。
    /// </summary>
    public IRunControlService RunControlService { get; }

    /// <summary>
    /// 启动工艺：开启批次上下文并串行下发 Start 命令，失败时服务内部已回滚批次。
    /// TODO：配方选择入口未接通，当前用占位配方；后续接入 IRecipeService 后替换为真实选中配方。
    /// </summary>
    public async Task StartAsync(CancellationToken cancellationToken = default)
        => await RunControlService.StartRecipeAsync(new Recipe { Name = "默认配方" }, cancellationToken);

    /// <summary>
    /// 停止当前工艺并结束批次为 Finished，实现批次闭环。
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken = default)
        => await RunControlService.StopAsync(cancellationToken);
}
