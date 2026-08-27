using System.Diagnostics;
using System.Threading;
using VPS.Core.Interfaces;
using VPS.Core.Models;
using VPS.DataAccess.Database;

namespace VPS.Services;

/// <summary>
/// 曲线服务，负责实时温度采样缓存以及批次曲线查询接口。
/// 批次运行期间采样先进待落盘队列，由 2 秒定时器或 100 条阈值双触发批量写入 SQLite。
/// </summary>
public sealed class TrendService : ITrendService, IAsyncDisposable
{
    private const int Capacity = 20000;
    private const int FlushThreshold = 100;
    private static readonly TimeSpan FlushInterval = TimeSpan.FromSeconds(2);

    private readonly Queue<TemperatureSample> _samples = new();
    private readonly object _gate = new();
    private readonly LocalDatabase _db;

    // 批次上下文：由 StartBatchAsync 置位、EndBatchAsync 清零，Append 据此决定是否入待落盘队列。
    private string? _currentBatchNo;
    private long _currentBatchId;
    private readonly object _batchGate = new();

    // 待落盘队列：定时器与阈值任一触发即批量入库，失败时数据回退队列避免丢失。
    private readonly List<TemperatureSample> _pendingWrites = new();
    private readonly object _pendingGate = new();
    private readonly Timer _flushTimer;
    private bool _disposed;

    /// <summary>
    /// 初始化曲线服务并启动 2 秒周期落盘定时器。
    /// </summary>
    public TrendService(LocalDatabase db)
    {
        _db = db;
        _flushTimer = new Timer(OnFlushTimerTick, null, FlushInterval, FlushInterval);
    }

    /// <summary>
    /// 新温度采样加入时触发。
    /// </summary>
    public event EventHandler<TemperatureSample>? SampleAdded;

    /// <summary>
    /// 获取当前实时曲线缓存。
    /// </summary>
    public IReadOnlyList<TemperatureSample> GetRealtimeSamples()
    {
        lock (_gate)
        {
            return _samples.ToList();
        }
    }

    /// <summary>
    /// 保存批次曲线信息。
    /// </summary>
    public async Task SaveBatchAsync(BatchInfo batch, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _db.Connection.InsertAsync(batch);
    }

    /// <summary>
    /// 查询指定批次的历史温度采样。
    /// </summary>
    public async Task<IReadOnlyList<TemperatureSample>> QueryBatchAsync(string batchNo, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var samples = await _db.Connection.Table<TemperatureSample>()
            .Where(sample => sample.BatchNo == batchNo)
            .OrderBy(sample => sample.Timestamp)
            .ToListAsync();

        return samples;
    }

    /// <summary>
    /// 分页查询历史批次列表。
    /// </summary>
    public async Task<IReadOnlyList<BatchInfo>> GetBatchListAsync(int pageSize, int pageIndex, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        pageSize = Math.Clamp(pageSize, 1, 500);
        pageIndex = Math.Max(0, pageIndex);

        var batches = await _db.Connection.Table<BatchInfo>()
            .OrderByDescending(batch => batch.StartedAt)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return batches;
    }

    /// <summary>
    /// 生成测试批次和自然数温度采样，用于验证数据库与历史曲线闭环。
    /// </summary>
    public async Task<string> GenerateTestBatchAsync(int pointCount, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        pointCount = Math.Clamp(pointCount, 1, 10000);

        var batchNo = $"TEST-{DateTime.Now:yyyyMMddHHmmss}";
        var start = DateTime.Now;
        var batch = new BatchInfo
        {
            BatchNo = batchNo,
            RecipeName = "测试批次",
            StartedAt = start,
            Status = BatchStatus.Running
        };

        await _db.Connection.InsertAsync(batch);

        var random = Random.Shared;
        var samples = new List<TemperatureSample>(pointCount * 2);
        for (var i = 0; i < pointCount; i++)
        {
            var zone1Temperature = Math.Round(25 + random.NextDouble() * 220, 1);
            var zone2Temperature = Math.Round(25 + random.NextDouble() * 220, 1);

            samples.Add(new TemperatureSample
            {
                BatchNo = batchNo,
                Timestamp = start.AddSeconds(i),
                ZoneNo = 1,
                ActualTemperature = zone1Temperature,
                TargetTemperature = 185
            });

            samples.Add(new TemperatureSample
            {
                BatchNo = batchNo,
                Timestamp = start.AddSeconds(i),
                ZoneNo = 2,
                ActualTemperature = zone2Temperature,
                TargetTemperature = 180
            });
        }

        cancellationToken.ThrowIfCancellationRequested();
        await _db.Connection.InsertAllAsync(samples);
        await _db.Connection.ExecuteAsync(
            "UPDATE BatchInfo SET Status = ?, FinishedAt = ? WHERE Id = ?",
            (int)BatchStatus.Finished, DateTime.Now, batch.Id);

        return batchNo;
    }

    /// <summary>
    /// 开始一个新批次：生成批次号、写入 BatchInfo、置内部批次上下文。
    /// 若已有运行批次则先按 Aborted 结束旧批次，避免上下文丢失。
    /// </summary>
    public async Task<string> StartBatchAsync(string recipeName, CancellationToken cancellationToken)
    {
        // 防止重复启动导致上一批次沦为僵尸数据：先结束旧批次。
        if (_currentBatchNo is not null)
            await EndBatchAsync(BatchStatus.Aborted, cancellationToken);

        var batchNo = $"B-{DateTime.Now:yyyyMMddHHmmss}";
        var batch = new BatchInfo
        {
            BatchNo = batchNo,
            RecipeName = recipeName,
            StartedAt = DateTime.Now,
            Status = BatchStatus.Running
        };

        cancellationToken.ThrowIfCancellationRequested();
        await _db.Connection.InsertAsync(batch);

        lock (_batchGate)
        {
            _currentBatchNo = batchNo;
            _currentBatchId = batch.Id;
        }

        // 新批次从零开始绘制实时曲线，避免与上一批次尾部叠加。
        lock (_gate)
        {
            _samples.Clear();
        }

        Debug.WriteLine($"[Trend] 批次已启动：BatchNo={batchNo}，Id={batch.Id}，Recipe={recipeName}");
        return batchNo;
    }

    /// <summary>
    /// 结束当前批次：冲刷待落盘队列并按指定状态更新 BatchInfo。
    /// </summary>
    public async Task EndBatchAsync(BatchStatus status, CancellationToken cancellationToken)
    {
        string? batchNo;
        long batchId;
        lock (_batchGate)
        {
            batchNo = _currentBatchNo;
            batchId = _currentBatchId;
            _currentBatchNo = null;
            _currentBatchId = 0;
        }

        if (batchNo is null)
            return;

        // 先清上下文再落盘：此后新到达的采样不再计入本批次待落盘队列。
        await FlushPendingWritesAsync();

        cancellationToken.ThrowIfCancellationRequested();
        await _db.Connection.ExecuteAsync(
            "UPDATE BatchInfo SET Status = ?, FinishedAt = ? WHERE Id = ?",
            (int)status, DateTime.Now, batchId);

        Debug.WriteLine($"[Trend] 批次已结束：BatchNo={batchNo}，Id={batchId}，Status={status}");
    }

    /// <summary>
    /// 从设备快照追加实时温度采样。
    /// 处于批次运行中时同步进入待落盘队列，达到阈值则触发批量入库。
    /// </summary>
    public void Append(DeviceSnapshot snapshot)
    {
        string? batchNo;
        lock (_batchGate)
        {
            batchNo = _currentBatchNo;
        }

        var shouldFlush = false;
        foreach (var zone in snapshot.TemperatureZones)
        {
            var sample = new TemperatureSample
            {
                BatchNo = batchNo ?? string.Empty,
                Timestamp = snapshot.Timestamp,
                ZoneNo = zone.ZoneNo,
                ActualTemperature = zone.ActualTemperature,
                TargetTemperature = zone.TargetTemperature
            };

            lock (_gate)
            {
                _samples.Enqueue(sample);
                // 环形缓存按容量裁剪，避免长时间运行导致内存持续增长。
                while (_samples.Count > Capacity)
                    _samples.Dequeue();
            }

            // 仅批次运行中采样入待落盘队列；空闲期采样仅保留实时缓存。
            if (batchNo is not null)
            {
                lock (_pendingGate)
                {
                    _pendingWrites.Add(sample);
                    if (_pendingWrites.Count >= FlushThreshold)
                        shouldFlush = true;
                }
            }

            SampleAdded?.Invoke(this, sample);
        }

        // 阈值触发：与定时器共用 FlushPendingWritesAsync，lock 内 Clear 保证只冲刷一次。
        if (shouldFlush)
            _ = FlushPendingWritesAsync();
    }

    /// <summary>
    /// 定时器回调：每 2 秒触发一次批量落盘，异常吞掉避免拖垮线程池。
    /// </summary>
    private async void OnFlushTimerTick(object? state)
    {
        try
        {
            await FlushPendingWritesAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Trend] 定时落盘异常: {ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>
    /// 批量落盘：取出待写队列快照后立即清空，InsertAllAsync 失败时回退队列防止丢数据。
    /// </summary>
    private async Task FlushPendingWritesAsync()
    {
        List<TemperatureSample> toFlush;
        lock (_pendingGate)
        {
            if (_pendingWrites.Count == 0)
                return;

            toFlush = new List<TemperatureSample>(_pendingWrites);
            _pendingWrites.Clear();
        }

        try
        {
            await _db.Connection.InsertAllAsync(toFlush);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Trend] 落盘失败，数据回退队列: {ex.GetType().Name}: {ex.Message}");
            // 回退到队首，保持时间顺序，等待下一轮重试。
            lock (_pendingGate)
            {
                _pendingWrites.InsertRange(0, toFlush);
            }
        }
    }

    /// <summary>
    /// 停止定时器并冲刷剩余待落盘数据，确保退出前不丢采样。
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;
        _disposed = true;

        await _flushTimer.DisposeAsync();

        try
        {
            await FlushPendingWritesAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Trend] 退出落盘异常: {ex.GetType().Name}: {ex.Message}");
        }
    }
}
