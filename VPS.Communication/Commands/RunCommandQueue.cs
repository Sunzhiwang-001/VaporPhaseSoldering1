using System.Threading.Channels;
using VPS.Core.Enums;
using VPS.Core.Interfaces;

namespace VPS.Communication.Commands;

/// <summary>
/// 运行命令队列，保证上位机控制命令按顺序写入 PLC。
/// </summary>
public sealed class RunCommandQueue : IRunCommandQueue, IAsyncDisposable
{
    private readonly ICommunicationService _communicationService;
    private readonly Channel<QueuedRunCommand> _channel;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _processTask;

    /// <summary>
    /// 初始化命令队列并启动后台处理任务。
    /// </summary>
    public RunCommandQueue(ICommunicationService communicationService)
    {
        _communicationService = communicationService;
        _channel = Channel.CreateUnbounded<QueuedRunCommand>(new UnboundedChannelOptions
        {
            // 单读者模型确保命令串行下发，多写者允许多个界面入口同时提交命令。
            SingleReader = true,
            SingleWriter = false
        });
        _processTask = Task.Run(() => ProcessLoopAsync(_cts.Token));
    }

    /// <summary>
    /// 将运行命令加入队列并等待执行结果。
    /// </summary>
    public async Task<bool> EnqueueAsync(RunCommandType command, CancellationToken cancellationToken)
    {
        var item = new QueuedRunCommand(command, cancellationToken);
        await _channel.Writer.WriteAsync(item, cancellationToken);
        return await item.Completion.Task;
    }

    /// <summary>
    /// 停止后台处理任务并释放队列资源。
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _channel.Writer.TryComplete();

        try
        {
            await _processTask;
        }
        catch
        {
            // Ignore shutdown exceptions.
        }
        finally
        {
            _cts.Dispose();
        }
    }

    private async Task ProcessLoopAsync(CancellationToken cancellationToken)
    {
        await foreach (var item in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            try
            {
                // 每条命令保留自己的取消令牌，避免被取消的操作继续写入 PLC。
                item.CancellationToken.ThrowIfCancellationRequested();
                await _communicationService.WriteCommandAsync(item.Command, item.CancellationToken);
                item.Completion.TrySetResult(true);
            }
            catch (OperationCanceledException ex)
            {
                item.Completion.TrySetCanceled(ex.CancellationToken);
            }
            catch (Exception ex)
            {
                item.Completion.TrySetException(ex);
            }
        }
    }

    /// <summary>
    /// 等待下发的运行命令项。
    /// </summary>
    private sealed record QueuedRunCommand(RunCommandType Command, CancellationToken CancellationToken)
    {
        public TaskCompletionSource<bool> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
