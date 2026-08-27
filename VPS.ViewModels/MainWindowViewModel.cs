using System.Collections.ObjectModel;
using System.ComponentModel;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Legends;
using OxyPlot.Series;
using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.ViewModels;

/// <summary>
/// 主窗口 ViewModel，聚合设备快照、曲线数据和导航按钮状态。
/// </summary>
public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly IAlarmService _alarmService;
    private readonly SynchronizationContext? _uiContext;
    private readonly DateTime _startedAt = DateTime.Now;
    private readonly LineSeries _temperatureSeries1;
    private readonly LineSeries _temperatureSeries2;
    private readonly LineSeries _pressureSeries;
    private DeviceSnapshot _snapshot = new();
    private bool _showTemperature1 = true;
    private bool _showTemperature2 = true;
    private bool _showPressure = true;

    /// <summary>
    /// 初始化主窗口展示数据并订阅设备快照更新。
    /// </summary>
    public MainWindowViewModel(IDeviceService deviceService, IAlarmService alarmService)
    {
        _alarmService = alarmService;
        _uiContext = SynchronizationContext.Current;

        PointStates = new ObservableCollection<PointStateRow>
        {
            new("RP", "P", "READY"),
            new("RA", "A", "AUTO"),
            new("R1", "1", "NC"),
            new("R2", "2", "NC"),
            new("R3", "3", "NC"),
            new("R4", "4-P", "NC")
        };

        ProfileSegments = new ObservableCollection<ProfileSegmentRow>
        {
            new("T > 217 C", "0 sec", "焊料液相线"),
            new("T 140-165 C", "0 sec", "预热区间"),
            new("T 160-200 C", "0 sec", "均温区间"),
            new("T >= 185 C", "0 sec", "峰值区间")
        };

        BottomButtons = new ObservableCollection<BottomButtonRow>
        {
            new("PWR", "电源", ""),
            new("KEY", "钥匙", ""),
            new("HOME", "总览", "Overview"),
            new("MON", "监控", "MonitoringView"),
            new("RUN", "运行", "RunControlView"),
            new("RCP", "配方", "RecipeView"),
            new("CUR", "曲线", "TrendView"),
            new("ALM", "报警", "AlarmView"),
            new("SET", "设置", "SettingsView"),
            new("STOP", "停止", "")
        };

        PlotModel = CreatePlotModel(out _temperatureSeries1, out _temperatureSeries2, out _pressureSeries);

        deviceService.SnapshotUpdated += (_, snapshot) => PostToUi(() => ApplySnapshot(snapshot));
    }

    /// <summary>
    /// 当前运行模式文本。
    /// </summary>
    public string ModeText => "Automatic";

    /// <summary>
    /// 当前设备状态文本。
    /// </summary>
    public string StatusText => Snapshot.RunState == Core.Enums.DeviceRunState.Running ? "Cycle running" : Snapshot.RunState.ToString();

    /// <summary>
    /// 当前工艺程序名称。
    /// </summary>
    public string ProgramName => "TEST-TMP";

    /// <summary>
    /// 当前已运行时长（秒）。
    /// </summary>
    public int ElapsedSeconds => (int)Snapshot.ProcessElapsed.TotalSeconds;

    /// <summary>
    /// 当前工艺步骤名称。
    /// </summary>
    public string CurrentStepText => "18 Close VP flap";

    /// <summary>
    /// 当前设备快照。
    /// </summary>
    public DeviceSnapshot Snapshot
    {
        get => _snapshot;
        private set
        {
            if (SetProperty(ref _snapshot, value))
            {
                OnPropertyChanged(nameof(StatusText));
                OnPropertyChanged(nameof(ElapsedSeconds));
                OnPropertyChanged(nameof(PressureText));
                OnPropertyChanged(nameof(TemperatureText));
                OnPropertyChanged(nameof(TemperatureRateText));
                OnPropertyChanged(nameof(ActiveAlarmCount));
            }
        }
    }

    /// <summary>
    /// 主曲线模型。
    /// </summary>
    public PlotModel PlotModel { get; }

    /// <summary>
    /// 关键点位状态列表。
    /// </summary>
    public ObservableCollection<PointStateRow> PointStates { get; }

    /// <summary>
    /// 工艺分段显示列表。
    /// </summary>
    public ObservableCollection<ProfileSegmentRow> ProfileSegments { get; }

    /// <summary>
    /// 底部导航按钮配置。
    /// </summary>
    public ObservableCollection<BottomButtonRow> BottomButtons { get; }

    /// <summary>
    /// 当前活动报警数量。
    /// </summary>
    public int ActiveAlarmCount => _alarmService.ActiveAlarms.Count;

    /// <summary>
    /// 真空压力文本。
    /// </summary>
    public string PressureText => $"{Snapshot.VacuumPressure:F0} mbar";

    /// <summary>
    /// 主温区温度文本。
    /// </summary>
    public string TemperatureText => Snapshot.TemperatureZones.FirstOrDefault()?.ActualTemperature.ToString("F1") + " C";

    /// <summary>
    /// 温度变化率文本。
    /// </summary>
    public string TemperatureRateText => $"{Snapshot.TemperatureRate:F2} C/s";

    /// <summary>
    /// 是否显示温区 1 曲线。
    /// </summary>
    public bool ShowTemperature1
    {
        get => _showTemperature1;
        set
        {
            if (SetProperty(ref _showTemperature1, value))
                SetSeriesVisibility(_temperatureSeries1, value);
        }
    }

    /// <summary>
    /// 是否显示温区 2 曲线。
    /// </summary>
    public bool ShowTemperature2
    {
        get => _showTemperature2;
        set
        {
            if (SetProperty(ref _showTemperature2, value))
                SetSeriesVisibility(_temperatureSeries2, value);
        }
    }

    /// <summary>
    /// 是否显示压力曲线。
    /// </summary>
    public bool ShowPressure
    {
        get => _showPressure;
        set
        {
            if (SetProperty(ref _showPressure, value))
                SetSeriesVisibility(_pressureSeries, value);
        }
    }

    /// <summary>
    /// 导出当前曲线快照的挂接入口。
    /// </summary>
    public void ExportPlotSnapshot()
    {
        // Hook for the UI command. The concrete file target is intentionally left for the next implementation step.
    }

    private static PlotModel CreatePlotModel(out LineSeries temperature1, out LineSeries temperature2, out LineSeries pressure)
    {
        var model = new PlotModel
        {
            PlotAreaBorderColor = OxyColor.FromRgb(130, 130, 130),
            PlotAreaBorderThickness = new OxyThickness(1),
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

        model.Axes.Add(new LinearAxis
        {
            Key = "TimeAxis",
            Position = AxisPosition.Bottom,
            Title = "Time / sec",
            Minimum = 0,
            Maximum = 300,
            MajorGridlineStyle = LineStyle.Dot,
            MinorGridlineStyle = LineStyle.Dot,
            MajorGridlineColor = OxyColor.FromRgb(190, 190, 190),
            MinorGridlineColor = OxyColor.FromRgb(225, 225, 225)
        });

        model.Axes.Add(new LinearAxis
        {
            Key = "TemperatureAxis",
            Position = AxisPosition.Left,
            Title = "C",
            Minimum = 0,
            Maximum = 280,
            MajorStep = 20,
            MajorGridlineStyle = LineStyle.Dot,
            MajorGridlineColor = OxyColor.FromRgb(190, 190, 190)
        });

        model.Axes.Add(new LinearAxis
        {
            Key = "PressureAxis",
            Position = AxisPosition.Right,
            Title = "mbar",
            Minimum = 0,
            Maximum = 1300,
            MajorStep = 100,
            MajorGridlineStyle = LineStyle.None
        });

        model.Series.Add(new RectangleBarSeries
        {
            Title = "Process window high",
            FillColor = OxyColor.FromAColor(120, OxyColor.FromRgb(156, 232, 80)),
            StrokeThickness = 0,
            Items = { new RectangleBarItem(0, 160, 300, 198) }
        });

        model.Series.Add(new RectangleBarSeries
        {
            Title = "Process window low",
            FillColor = OxyColor.FromAColor(120, OxyColor.FromRgb(238, 82, 70)),
            StrokeThickness = 0,
            Items = { new RectangleBarItem(0, 140, 300, 160) }
        });

        temperature1 = new LineSeries
        {
            Title = "T1",
            Color = OxyColor.FromRgb(27, 90, 180),
            StrokeThickness = 2,
            XAxisKey = "TimeAxis",
            YAxisKey = "TemperatureAxis"
        };

        temperature2 = new LineSeries
        {
            Title = "T2",
            Color = OxyColor.FromRgb(120, 72, 200),
            StrokeThickness = 2,
            XAxisKey = "TimeAxis",
            YAxisKey = "TemperatureAxis"
        };

        pressure = new LineSeries
        {
            Title = "Pressure",
            Color = OxyColor.FromRgb(20, 150, 120),
            StrokeThickness = 2,
            XAxisKey = "TimeAxis",
            YAxisKey = "PressureAxis"
        };

        model.Series.Add(temperature1);
        model.Series.Add(temperature2);
        model.Series.Add(pressure);

        return model;
    }

    private void ApplySnapshot(DeviceSnapshot snapshot)
    {
        Snapshot = snapshot;

        var x = snapshot.ProcessElapsed.TotalSeconds > 0
            ? snapshot.ProcessElapsed.TotalSeconds
            : (DateTime.Now - _startedAt).TotalSeconds;
        var zone1 = snapshot.TemperatureZones.FirstOrDefault(x => x.ZoneNo == 1);
        var zone2 = snapshot.TemperatureZones.FirstOrDefault(x => x.ZoneNo == 2);

        if (zone1 is not null)
            AppendPoint(_temperatureSeries1, x, zone1.ActualTemperature);

        if (zone2 is not null)
            AppendPoint(_temperatureSeries2, x, zone2.ActualTemperature);

        AppendPoint(_pressureSeries, x, snapshot.VacuumPressure);

        if (x > 300)
        {
            var timeAxis = PlotModel.Axes.First(axis => axis.Key == "TimeAxis");
            timeAxis.Minimum = x - 300;
            timeAxis.Maximum = x;
        }

        PlotModel.InvalidatePlot(true);
    }

    private static void AppendPoint(LineSeries series, double x, double y)
    {
        series.Points.Add(new DataPoint(x, y));
        while (series.Points.Count > 1200)
            series.Points.RemoveAt(0);
    }

    private void SetSeriesVisibility(Series series, bool visible)
    {
        series.IsVisible = visible;
        PlotModel.InvalidatePlot(false);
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

/// <summary>
/// 关键点位状态行。
/// </summary>
public sealed record PointStateRow(string Point, string Code, string State);

/// <summary>
/// 工艺分段显示行。
/// </summary>
public sealed record ProfileSegmentRow(string Name, string Time, string Description);

/// <summary>
/// 底部导航按钮定义。
/// </summary>
public sealed record BottomButtonRow(string Icon, string Label, string TargetView);
