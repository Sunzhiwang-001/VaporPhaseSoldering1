using VPS.Core.Models;

namespace VPS.Core.Interfaces;

/// <summary>
/// 曲线服务接口，负责实时采样、批次保存和历史曲线查询。
/// </summary>
public interface ITrendService
{
    /// <summary>新增采样点事件。</summary>
    event EventHandler<TemperatureSample>? SampleAdded;
    /// <summary>获取实时采样缓存。</summary>
    IReadOnlyList<TemperatureSample> GetRealtimeSamples();
    /// <summary>保存批次信息。</summary>
    Task SaveBatchAsync(BatchInfo batch, CancellationToken cancellationToken);
    /// <summary>查询指定批次的采样数据。</summary>
    Task<IReadOnlyList<TemperatureSample>> QueryBatchAsync(string batchNo, CancellationToken cancellationToken);
    /// <summary>分页查询历史批次列表。</summary>
    Task<IReadOnlyList<BatchInfo>> GetBatchListAsync(int pageSize, int pageIndex, CancellationToken cancellationToken);
    /// <summary>生成一批用于验证数据库和历史曲线的测试采样。</summary>
    Task<string> GenerateTestBatchAsync(int pointCount, CancellationToken cancellationToken);
    /// <summary>
    /// 开始一个新批次：生成批次号、写入 BatchInfo、置内部批次上下文，后续 Append 的采样将进入待落盘队列。
    /// 若已有运行批次则先按 Aborted 结束旧批次，避免上下文丢失。
    /// </summary>
    Task<string> StartBatchAsync(string recipeName, CancellationToken cancellationToken);
    /// <summary>
    /// 结束当前批次：冲刷待落盘队列并按指定状态更新 BatchInfo。
    /// </summary>
    Task EndBatchAsync(BatchStatus status, CancellationToken cancellationToken);
    /// <summary>从设备快照追加实时温度采样到缓存，若处于批次运行中则同步进入待落盘队列。</summary>
    void Append(DeviceSnapshot snapshot);
}
