using System.Collections.ObjectModel;
using System.Text;
using System.Threading;
using VPS.Communication.Mapping;
using VPS.Core.Enums;
using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.ViewModels;

/// <summary>
/// 通信与系统设置页面 ViewModel。
/// </summary>
public sealed class SettingsViewModel : ViewModelBase, IDisposable
{
    private readonly IConfigService _configService;
    private readonly IRunControlService _runControlService;
    private readonly ICommunicationService _comm;
    private readonly SynchronizationContext? _uiContext;
    private CancellationTokenSource? _reconnectCts;

    private bool _isConnected;
    private string _statusText = "未连接";
    private bool _statusIsGreen;
    private string _readResultText = "点击\"读取测试\"按钮，读取结果将显示在这里。";
    private ushort _readStartAddress;
    private ushort _readCount = 10;
    private ByteOrder _readByteOrder = ByteOrder.ABCD;
    private DataType _readDataType = DataType.UInt16;
    private ushort _writeAddress;
    private string _writeValueText = "0";
    private DataType _writeDataType = DataType.UInt16;

    /// <summary>
    /// 初始化设置页依赖。
    /// </summary>
    public SettingsViewModel(IConfigService configService, IRunControlService runControlService, ICommunicationService comm)
    {
        _configService = configService;
        _runControlService = runControlService;
        _comm = comm;
        _uiContext = SynchronizationContext.Current;

        ByteOrders = new ObservableCollection<ByteOrder> { ByteOrder.ABCD, ByteOrder.BADC, ByteOrder.CDAB, ByteOrder.DCBA };
        DataTypes = new ObservableCollection<DataType> { DataType.UInt16, DataType.Int16, DataType.UInt32, DataType.Int32, DataType.Float32 };

        // 调试测试功能默认值初始化
        CoilTestAddress = Communication.OutIndicatorCoilAddress;
        ParamReadAddress = Communication.TemperatureZone1Address;
        ParamReadLength = 1;
        ParamReadByteOrder = Communication.ByteOrder;
        ParamReadDataType = DataType.UInt16;
        ParamReadScale = Communication.TemperatureScale;
        ParamReadUnit = "°C";

        _comm.ConnectionStateChanged += OnConnectionStateChanged;
        UpdateConnectionStatus(_comm.State);
    }

    /// <summary>
    /// 当前通信配置。
    /// </summary>
    public CommunicationOptions Communication => _configService.Communication;

    /// <summary>
    /// 是否已连接。
    /// </summary>
    public bool IsConnected
    {
        get => _isConnected;
        private set => SetProperty(ref _isConnected, value);
    }

    /// <summary>
    /// 状态文本。
    /// </summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>
    /// 状态灯是否绿色。
    /// </summary>
    public bool StatusIsGreen
    {
        get => _statusIsGreen;
        private set => SetProperty(ref _statusIsGreen, value);
    }

    /// <summary>
    /// 读取结果文本。
    /// </summary>
    public string ReadResultText
    {
        get => _readResultText;
        set => SetProperty(ref _readResultText, value);
    }

    /// <summary>
    /// 读取起始地址。
    /// </summary>
    public ushort ReadStartAddress
    {
        get => _readStartAddress;
        set => SetProperty(ref _readStartAddress, value);
    }

    /// <summary>
    /// 读取长度。
    /// </summary>
    public ushort ReadCount
    {
        get => _readCount;
        set => SetProperty(ref _readCount, value);
    }

    /// <summary>
    /// 读取字节序。
    /// </summary>
    public ByteOrder ReadByteOrder
    {
        get => _readByteOrder;
        set => SetProperty(ref _readByteOrder, value);
    }

    /// <summary>
    /// 读取数据类型。
    /// </summary>
    public DataType ReadDataType
    {
        get => _readDataType;
        set => SetProperty(ref _readDataType, value);
    }

    /// <summary>
    /// 写入地址。
    /// </summary>
    public ushort WriteAddress
    {
        get => _writeAddress;
        set => SetProperty(ref _writeAddress, value);
    }

    /// <summary>
    /// 写入值文本。
    /// </summary>
    public string WriteValueText
    {
        get => _writeValueText;
        set => SetProperty(ref _writeValueText, value);
    }

    /// <summary>
    /// 写入数据类型。
    /// </summary>
    public DataType WriteDataType
    {
        get => _writeDataType;
        set => SetProperty(ref _writeDataType, value);
    }

    /// <summary>
    /// 自动重连（包装 Communication.AutoReconnect）。
    /// </summary>
    public bool AutoReconnect
    {
        get => Communication.AutoReconnect;
        set
        {
            if (Communication.AutoReconnect == value)
                return;

            // 先强制同步通信层内部 _options（避免引用不一致导致内层仍用旧值）
            _comm.SetAutoReconnect(value);
            Communication.AutoReconnect = value;
            OnPropertyChanged();

            if (!value)
            {
                // 取消勾选：立即终止任何已排队的重连任务
                _reconnectCts?.Cancel();
                _reconnectCts?.Dispose();
                _reconnectCts = null;

                // 如果还没真正连上（任何过渡态），立即复位UI并断开底层连接尝试
                if (_comm.State != ConnectionState.Connected)
                {
                    _ = Task.Run(async () =>
                    {
                        try { await _comm.DisconnectAsync(CancellationToken.None); } catch { }
                    });
                    IsConnected = false;
                    StatusIsGreen = false;
                    StatusText = "未连接";
                }

                // 无论什么状态都给明确提示
                string hint = "自动重连已关闭：后续通讯断线不会自动发起重连，需手动点击「连接」。";
                if (ReadResultText == null) ReadResultText = string.Empty;
                ReadResultText = ReadResultText.Length == 0 ? hint : ReadResultText + Environment.NewLine + hint;
            }
            else
            {
                string hint = "自动重连已开启：后续通讯断线将自动尝试重新连接。";
                if (ReadResultText == null) ReadResultText = string.Empty;
                ReadResultText = ReadResultText.Length == 0 ? hint : ReadResultText + Environment.NewLine + hint;
            }
        }
    }

    /// <summary>
    /// 字节序选项。
    /// </summary>
    public ObservableCollection<ByteOrder> ByteOrders { get; }

    /// <summary>
    /// 数据类型选项。
    /// </summary>
    public ObservableCollection<DataType> DataTypes { get; }

    /// <summary>
    /// 设置页专用：点击【点亮输出/关闭输出】按钮时，直接写入【线圈输出测试】分组框当前填写的 CoilTestAddress。
    /// 不再走 RunControlService（它写的是配置里固定的 OutIndicatorCoilAddress=100，不受分组框地址影响）。
    /// 结果直接追加到单数读取区大白框，便于用户确认。
    /// </summary>
    public async Task SetOutIndicatorAsync(bool on, CancellationToken cancellationToken)
    {
        ushort addr = CoilTestAddress;
        if (addr > 65535)
            throw new ArgumentOutOfRangeException(nameof(CoilTestAddress), $"线圈地址 {addr} 超出范围 0-65535。");

        string action = on ? "点亮输出" : "关闭输出";
        try
        {
            await _comm.WriteOutputAsync(addr, on, cancellationToken);

            string hex = $"0x{addr:X4}";
            string slaveInfo = Communication.SlaveId.ToString();
            string line1 = $"✓ 【{action}】写入成功：地址={addr} ({hex})，值={(on ? "ON (1)" : "OFF (0)")}";
            string line2 = $"  ↳ 底层调用：功能码 0x05 WriteSingleCoil，SlaveId={slaveInfo}，线圈偏移={addr}（十进制 {addr} = 十六进制 {hex}），位值={(on ? 1 : 0)}";

            if (ReadResultText == null) ReadResultText = string.Empty;
            ReadResultText = ReadResultText.Length == 0
                ? line1 + Environment.NewLine + line2
                : ReadResultText + Environment.NewLine + line1 + Environment.NewLine + line2;
        }
        catch (Exception ex)
        {
            string err = $"❌ 【{action}】写入失败：{ex.GetType().Name}: {ex.Message}（尝试写入地址={addr}）";
            if (ReadResultText == null) ReadResultText = string.Empty;
            ReadResultText = ReadResultText.Length == 0 ? err : ReadResultText + Environment.NewLine + err;
            throw;
        }
    }

    /// <summary>
    /// 连接命令。
    /// </summary>
    public async Task ConnectCommandAsync(CancellationToken cancellationToken)
    {
        try
        {
            _reconnectCts?.Cancel();
            _reconnectCts?.Dispose();
            _reconnectCts = null;

            await _comm.ConnectAsync(Communication, cancellationToken);
        }
        catch (Exception ex)
        {
            ReadResultText = $"连接失败: {ex.Message}";
        }
    }

    /// <summary>
    /// 断开命令。
    /// </summary>
    public async Task DisconnectCommandAsync(CancellationToken cancellationToken)
    {
        if (!IsConnected)
            return;

        try
        {
            _reconnectCts?.Cancel();
            _reconnectCts?.Dispose();
            _reconnectCts = null;

            await _comm.DisconnectAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            ReadResultText = $"断开失败: {ex.Message}";
        }
    }

    /// <summary>
    /// 读取测试命令。
    /// </summary>
    public async Task ReadTestCommandAsync(CancellationToken cancellationToken)
    {
        try
        {
            var raw = await _comm.ReadHoldingRegistersAsync(ReadStartAddress, ReadCount, cancellationToken);
            var converted = ByteOrderConverter.Apply(ReadByteOrder, raw);
            var lines = new List<string>();

            if (ReadDataType == DataType.UInt16 || ReadDataType == DataType.Int16)
            {
                for (int i = 0; i < converted.Length; i++)
                {
                    var v = ReadDataType == DataType.UInt16
                        ? converted[i].ToString()
                        : ((short)converted[i]).ToString();
                    lines.Add($"[{ReadStartAddress + i}] {v}");
                }
            }
            else
            {
                for (int i = 0; i + 1 < converted.Length; i += 2)
                {
                    uint raw32 = ((uint)converted[i] << 16) | converted[i + 1];
                    string v = ReadDataType switch
                    {
                        DataType.UInt32 => raw32.ToString(),
                        DataType.Int32 => unchecked((int)raw32).ToString(),
                        DataType.Float32 => BitConverter.Int32BitsToSingle(unchecked((int)raw32)).ToString("G9"),
                        _ => raw32.ToString()
                    };
                    lines.Add($"[{ReadStartAddress + i}:{ReadStartAddress + i + 1}] {v}");
                }
            }

            if (lines.Count == 0)
            {
                var rawParts = new List<string>();
                int maxPrint = Math.Min(raw.Length, 64);
                for (int i = 0; i < maxPrint; i++) rawParts.Add($"[{i}]={raw[i]}");
                string rawDec = string.Join(" ", rawParts);
                if (raw.Length > 64) rawDec += " ... (已截断)";
                ReadResultText =
                    $"读取到 {raw.Length} 个寄存器（起始地址 {ReadStartAddress}），但按当前类型 {ReadDataType} 解析无可显示条目。{Environment.NewLine}" +
                    $"建议：1) 选 UInt16 类型看每个寄存器；2) 或将长度调整到 >= 2 以解析 32 位类型。{Environment.NewLine}" +
                    $"原始数据(十进制):{Environment.NewLine}" + rawDec;
            }
            else
            {
                lines.Insert(0, $"读取成功，共 {lines.Count} 项（寄存器 {ReadStartAddress}~{ReadStartAddress + ReadCount - 1}）");
                ReadResultText = string.Join(Environment.NewLine, lines);
            }
        }
        catch (Exception ex)
        {
            ReadResultText = $"读取失败: {ex.GetType().Name}: {ex.Message}";
        }
    }

    /// <summary>
    /// 写入测试命令。
    /// </summary>
    public async Task WriteTestCommandAsync(CancellationToken cancellationToken)
    {
        try
        {
            ushort[] regs = WriteDataType switch
            {
                DataType.UInt16 => new[] { ushort.Parse(WriteValueText) },
                DataType.Int16 => new[] { (ushort)short.Parse(WriteValueText) },
                DataType.UInt32 => Pack32(uint.Parse(WriteValueText)),
                DataType.Int32 => Pack32(unchecked((uint)int.Parse(WriteValueText))),
                DataType.Float32 => Pack32(unchecked((uint)BitConverter.SingleToInt32Bits(float.Parse(WriteValueText)))),
                _ => throw new NotSupportedException($"不支持的写入类型: {WriteDataType}")
            };

            var toWrite = ByteOrderConverter.ReverseApply(Communication.ByteOrder, regs);

            if (toWrite.Length == 1)
            {
                await _comm.WriteHoldingRegisterAsync(WriteAddress, toWrite[0], cancellationToken);
            }
            else
            {
                await _comm.WriteHoldingRegistersAsync(WriteAddress, toWrite, cancellationToken);
            }

            var suffix = $"写入成功 addr={WriteAddress} val={WriteValueText}";
            ReadResultText = string.IsNullOrEmpty(ReadResultText) ? suffix : ReadResultText + Environment.NewLine + suffix;
        }
        catch (Exception ex)
        {
            ReadResultText = $"写入失败: {ex.GetType().Name}: {ex.Message}";
        }
    }

    /// <summary>
    /// 保存配置命令。
    /// </summary>
    public async Task SaveCommandAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _configService.SaveCommunicationAsync(Communication, cancellationToken);
            ReadResultText = string.IsNullOrEmpty(ReadResultText)
                ? "保存成功"
                : ReadResultText + Environment.NewLine + "保存成功";
        }
        catch (Exception ex)
        {
            ReadResultText = $"保存失败: {ex.Message}";
        }
    }

    #region 输出线圈测试

    private ushort _coilTestAddress;
    /// <summary>
    /// 线圈测试：目标线圈地址（0-65535）。
    /// </summary>
    public ushort CoilTestAddress
    {
        get => _coilTestAddress;
        set { if (_coilTestAddress == value) return; _coilTestAddress = value; OnPropertyChanged(); }
    }

    private bool _coilTestValue;
    /// <summary>
    /// 线圈测试：输出值（true=ON / false=OFF）。
    /// </summary>
    public bool CoilTestValue
    {
        get => _coilTestValue;
        set { if (_coilTestValue == value) return; _coilTestValue = value; OnPropertyChanged(); }
    }

    /// <summary>
    /// 线圈测试：ON/OFF 下拉选项。
    /// Key = 显示文本，Value = 对应 bool 值。
    /// </summary>
    public ObservableCollection<KeyValuePair<string, bool>> CoilValueOptions { get; } = new()
    {
        new KeyValuePair<string, bool>("ON (导通 / 1)", true),
        new KeyValuePair<string, bool>("OFF (断开 / 0)", false),
    };

    /// <summary>
    /// 线圈写入命令。
    /// </summary>
    public async Task CoilWriteTestAsync(CancellationToken cancellationToken)
    {
        try
        {
            // 1) 地址范围验证
            if (CoilTestAddress > 65535)
                throw new ArgumentOutOfRangeException(nameof(CoilTestAddress), "线圈地址必须在 0-65535 范围内。");

            // 记录原始地址（确保写入前后一致）
            ushort addrBefore = CoilTestAddress;
            bool valBefore = CoilTestValue;

            // 2) 调用通信层写线圈（底层参数全透传：addr=用户填的地址，没有写死任何值）
            await _comm.WriteOutputAsync(addrBefore, valBefore, cancellationToken);

            string status = valBefore ? "ON" : "OFF";
            string hex = $"0x{addrBefore:X4}";
            string slaveInfo = Communication.SlaveId.ToString();
            string suffix = $"✓ 线圈写入成功 addr={addrBefore} ({hex}) value={status}";
            // 关键：追加一行底层 Modbus 调用参数，证明没写死任何地址
            string debug = $"  ↳ 底层调用：功能码 0x05 WriteSingleCoil，SlaveId={slaveInfo}，线圈偏移={addrBefore}（十进制 {addrBefore} = 十六进制 {hex}），位值={(valBefore ? 1 : 0)}";
            if (ReadResultText == null) ReadResultText = string.Empty;
            ReadResultText = ReadResultText.Length == 0
                ? suffix + Environment.NewLine + debug
                : ReadResultText + Environment.NewLine + suffix + Environment.NewLine + debug;
        }
        catch (Exception ex)
        {
            ReadResultText = $"线圈写入失败: {ex.GetType().Name}: {ex.Message}";
        }
    }

    #endregion

    #region 单参数读取测试

    private ushort _paramReadAddress;
    public ushort ParamReadAddress
    {
        get => _paramReadAddress;
        set { if (_paramReadAddress == value) return; _paramReadAddress = value; OnPropertyChanged(); }
    }

    private ushort _paramReadLength = 1;
    public ushort ParamReadLength
    {
        get => _paramReadLength;
        set { if (_paramReadLength == value) return; _paramReadLength = value; OnPropertyChanged(); }
    }

    private ByteOrder _paramReadByteOrder;
    public ByteOrder ParamReadByteOrder
    {
        get => _paramReadByteOrder;
        set { if (_paramReadByteOrder == value) return; _paramReadByteOrder = value; OnPropertyChanged(); }
    }

    private DataType _paramReadDataType;
    public DataType ParamReadDataType
    {
        get => _paramReadDataType;
        set { if (_paramReadDataType == value) return; _paramReadDataType = value; OnPropertyChanged(); }
    }

    private double _paramReadScale = 1.0;
    public double ParamReadScale
    {
        get => _paramReadScale;
        set
        {
            // double 类型不能直接 == 比较；判断值未变更时才跳过（修复之前的"等于1.0就永远拒绝更新"的脑残bug）
            if (Math.Abs(_paramReadScale - value) < 1e-9) return;
            _paramReadScale = value;
            OnPropertyChanged();
        }
    }

    private string _paramReadUnit = string.Empty;
    public string ParamReadUnit
    {
        get => _paramReadUnit;
        set { if (_paramReadUnit == value) return; _paramReadUnit = value; OnPropertyChanged(); }
    }

    /// <summary>
    /// 参数读取命令。
    /// </summary>
    public async Task ParamReadTestAsync(CancellationToken cancellationToken)
    {
        try
        {
            // 1) 长度与类型的位宽校验
            int requiredWords = ParamReadDataType switch
            {
                DataType.UInt16 or DataType.Int16 => 1,
                DataType.UInt32 or DataType.Int32 or DataType.Float32 => 2,
                _ => 1
            };
            if (ParamReadLength < requiredWords)
                throw new InvalidOperationException($"类型 {ParamReadDataType} 至少需要读取 {requiredWords} 个寄存器，当前长度={ParamReadLength} 不足。");

            // 2) 调用通信层读取
            var raw = await _comm.ReadHoldingRegistersAsync(ParamReadAddress, ParamReadLength, cancellationToken);
            var ordered = ByteOrderConverter.ReverseApply(ParamReadByteOrder, raw);

            // 3) 复用解析并格式化（含缩放+单位）
            string parsed = ParseAndFormat(ordered, ParamReadDataType, ParamReadScale, ParamReadUnit, ParamReadAddress);

            string header = $"═══ 参数读取 addr={ParamReadAddress} len={ParamReadLength} type={ParamReadDataType} order={ParamReadByteOrder} scale={ParamReadScale} unit={ParamReadUnit} ═══";
            if (ReadResultText == null) ReadResultText = string.Empty;
            ReadResultText = ReadResultText.Length == 0
                ? header + Environment.NewLine + parsed
                : ReadResultText + Environment.NewLine + header + Environment.NewLine + parsed;
        }
        catch (Exception ex)
        {
            ReadResultText = $"参数读取失败: {ex.GetType().Name}: {ex.Message}";
        }
    }

    /// <summary>
    /// 解析寄存器并生成包含原始/解析/工程值的格式化文本。
    /// </summary>
    private string ParseAndFormat(ushort[] registers, DataType type, double scale, string unit, ushort startAddr)
    {
        var sb = new StringBuilder();

        // 先把所有寄存器原始值打印出来
        for (int i = 0; i < registers.Length; i++)
            sb.AppendLine($"  原始 [{startAddr + i}] = {registers[i]}");

        sb.Append("  └─ 解析: ");

        int pos = 0;
        int idx = 0;
        while (pos < registers.Length)
        {
            string val;
            string scaled;
            switch (type)
            {
                case DataType.UInt16:
                    ushort u = registers[pos++];
                    val = u.ToString();
                    double su16 = u * scale;
                    scaled = Math.Abs(scale - 1.0) < 1e-9 ? val : $"{su16:F3}";
                    sb.Append($"[#{idx++}] {val}");
                    if (Math.Abs(scale - 1.0) >= 1e-9 || !string.IsNullOrEmpty(unit))
                        sb.Append($"  → 工程值 {scaled}{unit}");
                    sb.Append("   ");
                    continue;
                case DataType.Int16:
                    short s = (short)registers[pos++];
                    val = s.ToString();
                    double ss16 = s * scale;
                    scaled = Math.Abs(scale - 1.0) < 1e-9 ? val : $"{ss16:F3}";
                    sb.Append($"[#{idx++}] {val}");
                    if (Math.Abs(scale - 1.0) >= 1e-9 || !string.IsNullOrEmpty(unit))
                        sb.Append($"  → 工程值 {scaled}{unit}");
                    sb.Append("   ");
                    continue;
                case DataType.UInt32:
                    if (pos + 1 >= registers.Length) { sb.Append("（长度不足跳过UInt32剩余）"); pos = registers.Length; continue; }
                    uint ui = (uint)((registers[pos] << 16) | registers[pos + 1]);
                    pos += 2;
                    val = ui.ToString();
                    double sui32 = ui * scale;
                    scaled = Math.Abs(scale - 1.0) < 1e-9 ? val : $"{sui32:F3}";
                    sb.Append($"[#{idx++}] {val}");
                    if (Math.Abs(scale - 1.0) >= 1e-9 || !string.IsNullOrEmpty(unit))
                        sb.Append($"  → 工程值 {scaled}{unit}");
                    sb.Append("   ");
                    continue;
                case DataType.Int32:
                    if (pos + 1 >= registers.Length) { sb.Append("（长度不足跳过Int32剩余）"); pos = registers.Length; continue; }
                    int i32 = (int)((registers[pos] << 16) | registers[pos + 1]);
                    pos += 2;
                    val = i32.ToString();
                    double si32 = i32 * scale;
                    scaled = Math.Abs(scale - 1.0) < 1e-9 ? val : $"{si32:F3}";
                    sb.Append($"[#{idx++}] {val}");
                    if (Math.Abs(scale - 1.0) >= 1e-9 || !string.IsNullOrEmpty(unit))
                        sb.Append($"  → 工程值 {scaled}{unit}");
                    sb.Append("   ");
                    continue;
                case DataType.Float32:
                    if (pos + 1 >= registers.Length) { sb.Append("（长度不足跳过Float32剩余）"); pos = registers.Length; continue; }
                    uint fb = (uint)((registers[pos] << 16) | registers[pos + 1]);
                    pos += 2;
                    float f = BitConverter.ToSingle(BitConverter.GetBytes(fb), 0);
                    val = f.ToString("F6");
                    double sf = f * scale;
                    scaled = Math.Abs(scale - 1.0) < 1e-9 ? val : $"{sf:F6}";
                    sb.Append($"[#{idx++}] {val}");
                    if (Math.Abs(scale - 1.0) >= 1e-9 || !string.IsNullOrEmpty(unit))
                        sb.Append($"  → 工程值 {scaled}{unit}");
                    sb.Append("   ");
                    continue;
                default:
                    sb.Append($"未知类型={type}");
                    pos = registers.Length;
                    continue;
            }
        }
        return sb.ToString();
    }

    #endregion

    private static ushort[] Pack32(uint value)
    {
        return new ushort[]
        {
            (ushort)((value >> 16) & 0xFFFF),
            (ushort)(value & 0xFFFF)
        };
    }

    private void OnConnectionStateChanged(object? sender, ConnectionState state)
    {
        void Update() => UpdateConnectionStatus(state);

        if (_uiContext != null)
            _uiContext.Post(_ => Update(), null);
        else
            Update();
    }

    private void UpdateConnectionStatus(ConnectionState state)
    {
        IsConnected = state == ConnectionState.Connected;
        StatusIsGreen = state == ConnectionState.Connected;
        StatusText = state switch
        {
            ConnectionState.Disconnected => "未连接",
            ConnectionState.Connecting => "连接中",
            ConnectionState.Connected => "连接成功",
            ConnectionState.Reconnecting => "重连中",
            ConnectionState.Faulted => "连接失败",
            _ => state.ToString()
        };

        if (AutoReconnect && (state == ConnectionState.Disconnected || state == ConnectionState.Faulted))
        {
            ScheduleReconnect();
        }
    }

    private void ScheduleReconnect()
    {
        _reconnectCts?.Cancel();
        _reconnectCts?.Dispose();
        _reconnectCts = new CancellationTokenSource();
        var ct = _reconnectCts.Token;
        var delay = Communication.ReconnectIntervalMs > 0 ? Communication.ReconnectIntervalMs : 3000;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delay, ct);
                if (ct.IsCancellationRequested)
                    return;
                if (_comm.State == ConnectionState.Connected)
                    return;

                void Post()
                {
                    if (ct.IsCancellationRequested) return;
                    if (AutoReconnect)
                    {
                        _ = ConnectCommandAsync(ct);
                    }
                }

                if (_uiContext != null)
                    _uiContext.Post(_ => Post(), null);
                else
                    Post();
            }
            catch (OperationCanceledException)
            {
            }
        }, ct);
    }

    /// <summary>
    /// 释放资源。
    /// </summary>
    public void Dispose()
    {
        _comm.ConnectionStateChanged -= OnConnectionStateChanged;
        _reconnectCts?.Cancel();
        _reconnectCts?.Dispose();
        _reconnectCts = null;
    }
}

