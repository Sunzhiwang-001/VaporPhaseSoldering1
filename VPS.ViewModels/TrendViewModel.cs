using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Legends;
using OxyPlot.Series;
using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.ViewModels;

/// <summary>
/// 曲线趋势页面 ViewModel。
/// </summary>
public sealed class TrendViewModel : ViewModelBase
{
    private readonly ITrendService _trendService;
    private readonly SynchronizationContext? _uiContext;
    private readonly DateTime _startedAt = DateTime.Now;
    private readonly LineSeries _temp1Series;
    private readonly LineSeries _temp2Series;
    private BatchInfo? _selectedBatch;
    private double _currentTemp1;
    private double _currentTemp2;
    private bool _isHistoryMode;
    private string _batchInfoText = "未开始";
    private string _statusText = "实时曲线";

    /// <summary>
    /// 初始化曲线服务引用并构建图表。
    /// </summary>
    public TrendViewModel(ITrendService trendService)
    {
        _trendService = trendService;
        _uiContext = SynchronizationContext.Current;

        PlotModel = CreatePlotModel(out _temp1Series, out _temp2Series);

        _trendService.SampleAdded += OnSampleAdded;
    }

    /// <summary>
    /// 历史批次列表。
    /// </summary>
    public ObservableCollection<BatchInfo> BatchList { get; } = [];

    /// <summary>
    /// 当前选中的历史批次。
    /// </summary>
    public BatchInfo? SelectedBatch
    {
        get => _selectedBatch;
        set
        {
            if (SetProperty(ref _selectedBatch, value) && value is not null)
                _ = LoadHistoryAsync(value);
        }
    }

    /// <summary>
    /// 是否处于历史曲线模式。
    /// </summary>
    public bool IsHistoryMode
    {
        get => _isHistoryMode;
        private set => SetProperty(ref _isHistoryMode, value);
    }

    /// <summary>
    /// 温区1当前温度。
    /// </summary>
    public double CurrentTemp1
    {
        get => _currentTemp1;
        private set => SetProperty(ref _currentTemp1, value);
    }

    /// <summary>
    /// 温区2当前温度。
    /// </summary>
    public double CurrentTemp2
    {
        get => _currentTemp2;
        private set => SetProperty(ref _currentTemp2, value);
    }

    /// <summary>
    /// 批次信息文本。
    /// </summary>
    public string BatchInfoText
    {
        get => _batchInfoText;
        private set => SetProperty(ref _batchInfoText, value);
    }

    /// <summary>
    /// 曲线页面状态文本。
    /// </summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>
    /// 实时温度曲线模型。
    /// </summary>
    public PlotModel PlotModel { get; }

    /// <summary>
    /// 缓存信息文本。
    /// </summary>
    public string CacheInfo => "环形缓冲区（容量 20000）";

    /// <summary>
    /// 加载最近历史批次列表。
    /// </summary>
    public async Task LoadBatchListAsync(CancellationToken cancellationToken = default)
    {
        var batches = await _trendService.GetBatchListAsync(50, 0, cancellationToken);

        PostToUi(() =>
        {
            BatchList.Clear();
            foreach (var batch in batches)
                BatchList.Add(batch);
        });
    }

    /// <summary>
    /// 生成测试批次，并刷新历史列表和曲线。
    /// </summary>
    public async Task GenerateTestBatchAsync(CancellationToken cancellationToken = default)
    {
        var batchNo = await _trendService.GenerateTestBatchAsync(300, cancellationToken);
        await LoadBatchListAsync(cancellationToken);

        PostToUi(() =>
        {
            StatusText = $"已生成测试批次：{batchNo}";
            SelectedBatch = BatchList.FirstOrDefault(batch => batch.BatchNo == batchNo);
        });
    }

    /// <summary>
    /// 导出当前选中批次的历史温度采样数据。
    /// </summary>
    public async Task ExportSelectedBatchAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (SelectedBatch is null)
            throw new InvalidOperationException("请先选择要导出的历史批次。");

        var samples = await _trendService.QueryBatchAsync(SelectedBatch.BatchNo, cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("批次号,采样时间,温区,实际温度,目标温度");

        foreach (var sample in samples.OrderBy(sample => sample.Timestamp).ThenBy(sample => sample.ZoneNo))
        {
            cancellationToken.ThrowIfCancellationRequested();
            builder.Append(SelectedBatch.BatchNo);
            builder.Append(',');
            builder.Append(sample.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
            builder.Append(',');
            builder.Append(sample.ZoneNo.ToString(CultureInfo.InvariantCulture));
            builder.Append(',');
            builder.Append(sample.ActualTemperature.ToString("F1", CultureInfo.InvariantCulture));
            builder.Append(',');
            builder.AppendLine(sample.TargetTemperature.ToString("F1", CultureInfo.InvariantCulture));
        }

        await File.WriteAllTextAsync(filePath, builder.ToString(), new UTF8Encoding(true), cancellationToken);
        StatusText = $"已导出：{Path.GetFileName(filePath)}";
    }

    /// <summary>
    /// 切换到实时曲线显示。
    /// </summary>
    public void ShowRealtime()
    {
        IsHistoryMode = false;
        StatusText = "实时曲线";
        BatchInfoText = "实时";
        PlotModel.Series.Clear();
        PlotModel.Series.Add(_temp1Series);
        PlotModel.Series.Add(_temp2Series);
        var timeAxis = PlotModel.Axes.First(axis => axis.Key == "TimeAxis");
        timeAxis.Minimum = double.NaN;
        timeAxis.Maximum = double.NaN;
        timeAxis.Zoom(double.NaN, double.NaN);
        PlotModel.InvalidatePlot(true);
    }

    /// <summary>
    /// 切换到历史曲线显示。
    /// </summary>
    public async Task ShowHistoryAsync(CancellationToken cancellationToken = default)
    {
        IsHistoryMode = true;
        StatusText = "历史曲线";
        await LoadBatchListAsync(cancellationToken);

        if (SelectedBatch is not null)
            await LoadHistoryAsync(SelectedBatch, cancellationToken);
    }

    private static PlotModel CreatePlotModel(out LineSeries temp1, out LineSeries temp2)
    {
        var model = new PlotModel
        {
            PlotAreaBorderColor = OxyColor.FromRgb(130, 130, 130),
            Background = OxyColors.White,
            TextColor = OxyColor.FromRgb(55, 55, 55)
        };

        model.Legends.Add(new Legend
        {
            LegendPlacement = LegendPlacement.Inside,
            LegendPosition = LegendPosition.TopRight,
            LegendBackground = OxyColor.FromAColor(180, OxyColors.White),
            LegendBorder = OxyColors.LightGray
        });

        model.Axes.Add(new DateTimeAxis
        {
            Key = "TimeAxis",
            Position = AxisPosition.Bottom,
            Title = "时间",
            StringFormat = "HH:mm:ss",
            MajorGridlineStyle = LineStyle.Dot,
            MajorGridlineColor = OxyColor.FromRgb(190, 190, 190),
            MinorGridlineColor = OxyColor.FromRgb(225, 225, 225)
        });

        model.Axes.Add(new LinearAxis
        {
            Key = "TemperatureAxis",
            Position = AxisPosition.Left,
            Title = "C",
            Minimum = 0,
            Maximum = 360,
            MajorStep = 20,
            MajorGridlineStyle = LineStyle.Dot,
            MajorGridlineColor = OxyColor.FromRgb(190, 190, 190)
        });

        temp1 = CreateTemperatureSeries("T1", OxyColor.FromRgb(27, 90, 180));
        temp2 = CreateTemperatureSeries("T2", OxyColor.FromRgb(120, 72, 200));

        model.Series.Add(temp1);
        model.Series.Add(temp2);

        return model;
    }

    private async Task LoadHistoryAsync(BatchInfo batch, CancellationToken cancellationToken = default)
    {
        var samples = await _trendService.QueryBatchAsync(batch.BatchNo, cancellationToken);

        PostToUi(() =>
        {
            IsHistoryMode = true;
            StatusText = $"历史曲线：{batch.BatchNo}";
            BatchInfoText = batch.BatchNo;
            PlotModel.Series.Clear();

            foreach (var group in samples.GroupBy(sample => sample.ZoneNo).OrderBy(group => group.Key))
            {
                var series = CreateTemperatureSeries($"温区{group.Key}", GetZoneColor(group.Key));
                foreach (var sample in group.OrderBy(sample => sample.Timestamp))
                {
                    series.Points.Add(new DataPoint(DateTimeAxis.ToDouble(sample.Timestamp), sample.ActualTemperature));
                }

                PlotModel.Series.Add(series);
            }

            var lastZone1 = samples.LastOrDefault(sample => sample.ZoneNo == 1);
            var lastZone2 = samples.LastOrDefault(sample => sample.ZoneNo == 2);
            if (lastZone1 is not null)
                CurrentTemp1 = lastZone1.ActualTemperature;
            if (lastZone2 is not null)
                CurrentTemp2 = lastZone2.ActualTemperature;

            var timeAxis = PlotModel.Axes.First(axis => axis.Key == "TimeAxis");
            timeAxis.Minimum = double.NaN;
            timeAxis.Maximum = double.NaN;
            timeAxis.Zoom(double.NaN, double.NaN);

            PlotModel.InvalidatePlot(true);
        });
    }

    private void OnSampleAdded(object? sender, TemperatureSample sample)
    {
        if (IsHistoryMode)
            return;

        PostToUi(() => ApplySample(sample));
    }

    private void ApplySample(TemperatureSample sample)
    {
        var x = DateTimeAxis.ToDouble(sample.Timestamp);

        if (sample.ZoneNo == 1)
        {
            CurrentTemp1 = sample.ActualTemperature;
            _temp1Series.Points.Add(new DataPoint(x, sample.ActualTemperature));
            TrimSeries(_temp1Series);
        }
        else if (sample.ZoneNo == 2)
        {
            CurrentTemp2 = sample.ActualTemperature;
            _temp2Series.Points.Add(new DataPoint(x, sample.ActualTemperature));
            TrimSeries(_temp2Series);
        }

        var window = TimeSpan.FromMinutes(5).TotalDays;
        if (x - PlotModel.Axes.First(a => a.Key == "TimeAxis").ActualMinimum > window)
        {
            var timeAxis = PlotModel.Axes.First(a => a.Key == "TimeAxis");
            timeAxis.Minimum = x - window;
            timeAxis.Maximum = x;
        }

        PlotModel.InvalidatePlot(true);
    }

    private static LineSeries CreateTemperatureSeries(string title, OxyColor color)
        => new()
        {
            Title = title,
            Color = color,
            StrokeThickness = 2,
            XAxisKey = "TimeAxis",
            YAxisKey = "TemperatureAxis"
        };

    private static OxyColor GetZoneColor(int zoneNo)
        => zoneNo switch
        {
            1 => OxyColor.FromRgb(27, 90, 180),
            2 => OxyColor.FromRgb(120, 72, 200),
            3 => OxyColor.FromRgb(20, 150, 120),
            4 => OxyColor.FromRgb(220, 120, 40),
            _ => OxyColor.FromRgb(80, 80, 80)
        };

    private static void TrimSeries(LineSeries series)
    {
        while (series.Points.Count > 1200)
            series.Points.RemoveAt(0);
    }

    private void PostToUi(Action action)
    {
        if (_uiContext is null)
        {
            action();
            return;
        }

        _uiContext.Post(_ => action(), null);
    }
}
