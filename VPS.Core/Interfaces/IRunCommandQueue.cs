using VPS.Core.Enums;

namespace VPS.Core.Interfaces;

/// <summary>
/// 运行命令队列接口，用于串行化 PLC 命令下发。
/// </summary>
public interface IRunCommandQueue
{
    /// <summary>将运行命令加入队列并等待执行结果。</summary>
    Task<bool> EnqueueAsync(RunCommandType command, CancellationToken cancellationToken);
}
