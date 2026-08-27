using System.Diagnostics;
using System.Net.Sockets;
using NModbus;
using VPS.Core.Enums;
using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.Communication.Modbus;

/// <summary>
/// 汇川 Easy523 PLC 的 Modbus-TCP 通信服务。
/// </summary>
public sealed class Easy523ModbusCommunicationService : ICommunicationService, IAsyncDisposable
{
    private readonly DateTime _startedAt = DateTime.Now;
    private readonly SemaphoreSlim _busLock = new(1, 1);
    private readonly ModbusFactory _factory = new();
    private readonly ushort[] _simRegisters = new ushort[65536];
    private bool[]? _simCoils;
    private bool _simRegistersInitialized;
    private CommunicationOptions _options = new();
    private TcpClient? _tcpClient;
    private IModbusMaster? _master;

    public Easy523ModbusCommunicationService()
    {
        for (int i = 0; i < _simRegisters.Length; i++)
        {
            _simRegisters[i] = (ushort)i;
        }
        // 仿真模式：线圈内存（8192个线圈足够覆盖汇川所有区）
        _simCoils = new bool[8192];
        _simRegistersInitialized = true;
    }

    /// <summary>
    /// 通信连接状态变化事件。
    /// </summary>
    public event EventHandler<ConnectionState>? ConnectionStateChanged;

    /// <summary>
    /// 当前通信连接状态。
    /// </summary>
    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    /// <summary>
    /// 按指定通信参数连接 PLC。
    /// </summary>
    public async Task ConnectAsync(CommunicationOptions options, CancellationToken cancellationToken)
    {
        _options = options;

        if (_options.UseSimulation)
        {
            if (!_simRegistersInitialized)
            {
                for (int i = 0; i < _simRegisters.Length; i++)
                {
                    _simRegisters[i] = (ushort)i;
                }
                _simCoils ??= new bool[8192];
                _simRegistersInitialized = true;
            }
            Debug.WriteLine("[Modbus] 使用仿真模式，跳过连接");
            SetState(ConnectionState.Connected);
            return;
        }

        Debug.WriteLine($"[Modbus] 正在连接 {_options.IpAddress}:{_options.Port} ...");
        await _busLock.WaitAsync(cancellationToken);
        try
        {
            SetState(ConnectionState.Connecting);
            await DisposeConnectionAsync();

            _tcpClient = new TcpClient();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_options.ConnectTimeoutMs > 0 ? _options.ConnectTimeoutMs : _options.TimeoutMs);
            try
            {
                await _tcpClient.ConnectAsync(_options.IpAddress, _options.Port, timeout.Token);
            }
            catch (Exception)
            {
                _tcpClient.Dispose();
                _tcpClient = null;
                throw;
            }
            _master = _factory.CreateMaster(_tcpClient);
            if (_options.ReceiveTimeoutMs > 0)
            {
                _master.Transport.ReadTimeout = _options.ReceiveTimeoutMs;
                _master.Transport.WriteTimeout = _options.ReceiveTimeoutMs;
                Debug.WriteLine($"[Modbus] 读写超时已应用：ReadTimeout/WriteTimeout = {_options.ReceiveTimeoutMs}ms");
            }
            Debug.WriteLine($"[Modbus] 连接成功 {_options.IpAddress}:{_options.Port}");
            SetState(ConnectionState.Connected);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Modbus] 连接失败: {ex.GetType().Name}: {ex.Message}");
            SetState(ConnectionState.Faulted);
            throw;
        }
        finally
        {
            _busLock.Release();
        }
    }

    /// <summary>
    /// 主动断开 PLC 连接。
    /// </summary>
    public async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        await _busLock.WaitAsync(cancellationToken);
        try
        {
            await DisposeConnectionAsync();
            SetState(ConnectionState.Disconnected);
        }
        finally
        {
            _busLock.Release();
        }
    }

    public void SetAutoReconnect(bool enabled)
    {
        if (_options != null)
            _options.AutoReconnect = enabled;
    }

    /// <summary>
    /// 读取 PLC 保持寄存器并转换为设备快照。
    /// </summary>
    public async Task<DeviceSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken)
    {
        if (_options.UseSimulation)
            return CreateSimulationSnapshot();

        await EnsureConnectedAsync(cancellationToken);

        await _busLock.WaitAsync(cancellationToken);
        try
        {
            var temperature1Raw = await _master!.ReadHoldingRegistersAsync(_options.SlaveId, _options.TemperatureZone1Address, 1);
            var temperature2Raw = await _master.ReadHoldingRegistersAsync(_options.SlaveId, _options.TemperatureZone2Address, 1);
            var pressureRaw = await _master.ReadHoldingRegistersAsync(_options.SlaveId, _options.VacuumPressureAddress, 1);
            var runStateRaw = await _master.ReadHoldingRegistersAsync(_options.SlaveId, _options.RunStateAddress, 1);
            var processSecondsRaw = await _master.ReadHoldingRegistersAsync(_options.SlaveId, _options.ProcessSecondsAddress, 1);

            Debug.WriteLine($"[Modbus] D0={temperature1Raw[0]}, D2={temperature2Raw[0]}, D4={pressureRaw[0]}, D10={runStateRaw[0]}, D11={processSecondsRaw[0]}");

            var temp1 = temperature1Raw[0] * _options.TemperatureScale;
            var temp2 = temperature2Raw[0] * _options.TemperatureScale;
            var pressure = pressureRaw[0] * _options.PressureScale;

            return new DeviceSnapshot
            {
                Timestamp = DateTime.Now,
                RunState = ToRunState(runStateRaw[0]),
                DoorClosed = true,
                LiquidLevel = 0,
                WaterFlow = 0,
                PlatformPosition = 0,
                VacuumPressure = pressure,
                TemperatureRate = 0,
                ProcessElapsed = TimeSpan.FromSeconds(processSecondsRaw[0]),
                TemperatureZones =
                [
                    new TemperatureZoneSnapshot { ZoneNo = 1, ActualTemperature = temp1, TargetTemperature = 185 },
                    new TemperatureZoneSnapshot { ZoneNo = 2, ActualTemperature = temp2, TargetTemperature = 180 }
                ]
            };
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Modbus] ReadSnapshotAsync 异常: {ex.GetType().Name}: {ex.Message}");
            SetState(ConnectionState.Faulted);
            await DisposeConnectionAsync();
            throw;
        }
        finally
        {
            _busLock.Release();
        }
    }

    /// <summary>
    /// 下发运行控制命令：Start/Stop/Reset 写单保持寄存器（功能码 06），其他命令地址待 PLC 工程师确认点表。
    /// </summary>
    public async Task WriteCommandAsync(RunCommandType command, CancellationToken cancellationToken)
    {
        var (address, value) = command switch
        {
            RunCommandType.Start => (_options.StartCommandAddress, _options.StartCommandValue),
            RunCommandType.Stop => (_options.StopCommandAddress, _options.StopCommandValue),
            RunCommandType.Reset => (_options.ResetCommandAddress, _options.ResetCommandValue),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command, "当前仅支持 Start/Stop/Reset 命令寄存器下发，Pause/Jog/Step 命令地址待 PLC 工程师确认点表")
        };

        if (_options.UseSimulation)
        {
            await _busLock.WaitAsync(cancellationToken);
            try
            {
                if (address < _simRegisters.Length)
                    _simRegisters[address] = value;
                Debug.WriteLine($"[WriteCommand] 仿真模式：模拟下发 {command}，Address={address}（0x{address:X4}），Value={value}");
            }
            finally
            {
                _busLock.Release();
            }
            return;
        }

        await EnsureConnectedAsync(cancellationToken);

        await _busLock.WaitAsync(cancellationToken);
        try
        {
            Debug.WriteLine($"[WriteCommand] 下发 {command}：SlaveId={_options.SlaveId}，Address={address}（0x{address:X4}），Value={value}");
            await _master!.WriteSingleRegisterAsync(_options.SlaveId, address, value);
            Debug.WriteLine($"[WriteCommand] {command} 下发成功");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[WriteCommand] {command} 下发异常: {ex.GetType().Name}: {ex.Message}");
            SetState(ConnectionState.Faulted);
            await DisposeConnectionAsync();
            throw;
        }
        finally
        {
            _busLock.Release();
        }
    }

    /// <summary>
    /// 向指定线圈写入单个输出位。
    /// </summary>
    public async Task WriteOutputAsync(ushort coilAddress, bool value, CancellationToken cancellationToken)
    {
        if (_options.UseSimulation)
        {
            // 仿真模式：真实写入仿真数组，范围 0-8191
            if (coilAddress < 8192 && _simCoils != null)
            {
                _simCoils[coilAddress] = value;
                Debug.WriteLine($"[WriteOutput] 仿真模式写入成功：coilAddress={coilAddress} value={value}");
            }
            else
            {
                Debug.WriteLine($"[WriteOutput] 仿真模式：coilAddress={coilAddress} 超出 0-8191 范围，忽略。");
            }
            // 仿真模式也返回成功（因为写入了内存数组）
            return;
        }

        Debug.WriteLine($"[WriteOutput] 准备真实写入：SlaveId={_options.SlaveId}，CoilAddress={coilAddress}（0x{coilAddress:X4}），Value={value}，State={State}");

        await EnsureConnectedAsync(cancellationToken);

        await _busLock.WaitAsync(cancellationToken);
        try
        {
            Debug.WriteLine($"[WriteOutput] 已连接，开始 NModbus.WriteSingleCoilAsync(SlaveId={_options.SlaveId}, addr={coilAddress}, val={value})");
            await _master!.WriteSingleCoilAsync(_options.SlaveId, coilAddress, value);
            Debug.WriteLine($"[WriteOutput] NModbus 返回无异常：SlaveId={_options.SlaveId}，Addr={coilAddress}（0x{coilAddress:X4}），Val={value}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[WriteOutput] 写入异常：{ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            SetState(ConnectionState.Faulted);
            await DisposeConnectionAsync();
            throw;
        }
        finally
        {
            _busLock.Release();
        }
    }

    /// <summary>
    /// Modbus 功能码 03 单次最多读取 125 个寄存器（NModbus 硬限制 + 协议 ADU 上限）。
    /// </summary>
    private const int MaxReadCountPerRequest = 125;

    /// <summary>
    /// 读取保持寄存器：超过 125 个时自动按 125/包分片读取并拼接，对上层透明。
    /// </summary>
    public async Task<ushort[]> ReadHoldingRegistersAsync(ushort startAddress, ushort count, CancellationToken cancellationToken)
    {
        if (count == 0)
            return Array.Empty<ushort>();

        if (_options.UseSimulation)
        {
            await _busLock.WaitAsync(cancellationToken);
            try
            {
                CreateSimulationSnapshot();
                var result = new ushort[count];
                int addr = startAddress;
                for (int i = 0; i < count && addr + i < _simRegisters.Length; i++)
                {
                    result[i] = _simRegisters[addr + i];
                }
                return result;
            }
            finally
            {
                _busLock.Release();
            }
        }

        await EnsureConnectedAsync(cancellationToken);

        await _busLock.WaitAsync(cancellationToken);
        try
        {
            // 单包以内直接走底层，避免分片开销。
            if (count <= MaxReadCountPerRequest)
                return await _master!.ReadHoldingRegistersAsync(_options.SlaveId, startAddress, count);

            // 超过 125：按 125/包分片，最后一包为余数。
            var total = new ushort[count];
            int written = 0;
            while (written < count)
            {
                int chunk = Math.Min(MaxReadCountPerRequest, count - written);
                ushort chunkStart = unchecked((ushort)(startAddress + written));
                Debug.WriteLine($"[Modbus] 分片读取：start={chunkStart}, count={chunk} (progress={written}/{count})");
                var seg = await _master!.ReadHoldingRegistersAsync(_options.SlaveId, chunkStart, unchecked((ushort)chunk));
                Array.Copy(seg, 0, total, written, seg.Length);
                written += seg.Length;
            }
            return total;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Modbus] ReadHoldingRegistersAsync 异常: {ex.GetType().Name}: {ex.Message}");
            SetState(ConnectionState.Faulted);
            await DisposeConnectionAsync();
            throw;
        }
        finally
        {
            _busLock.Release();
        }
    }

    /// <summary>
    /// 写入单个保持寄存器。
    /// </summary>
    public async Task WriteHoldingRegisterAsync(ushort address, ushort value, CancellationToken cancellationToken)
    {
        if (_options.UseSimulation)
        {
            await _busLock.WaitAsync(cancellationToken);
            try
            {
                _simRegisters[address] = value;
                return;
            }
            finally
            {
                _busLock.Release();
            }
        }

        await EnsureConnectedAsync(cancellationToken);

        await _busLock.WaitAsync(cancellationToken);
        try
        {
            await _master!.WriteSingleRegisterAsync(_options.SlaveId, address, value);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Modbus] WriteHoldingRegisterAsync 异常: {ex.GetType().Name}: {ex.Message}");
            SetState(ConnectionState.Faulted);
            await DisposeConnectionAsync();
            throw;
        }
        finally
        {
            _busLock.Release();
        }
    }

    /// <summary>
    /// 写入多个保持寄存器。
    /// </summary>
    public async Task WriteHoldingRegistersAsync(ushort address, ushort[] values, CancellationToken cancellationToken)
    {
        if (_options.UseSimulation)
        {
            await _busLock.WaitAsync(cancellationToken);
            try
            {
                int addr = address;
                for (int i = 0; i < values.Length && addr + i < _simRegisters.Length; i++)
                {
                    _simRegisters[addr + i] = values[i];
                }
                return;
            }
            finally
            {
                _busLock.Release();
            }
        }

        await EnsureConnectedAsync(cancellationToken);

        await _busLock.WaitAsync(cancellationToken);
        try
        {
            await _master!.WriteMultipleRegistersAsync(_options.SlaveId, address, values);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Modbus] WriteHoldingRegistersAsync 异常: {ex.GetType().Name}: {ex.Message}");
            SetState(ConnectionState.Faulted);
            await DisposeConnectionAsync();
            throw;
        }
        finally
        {
            _busLock.Release();
        }
    }

    /// <summary>
    /// 释放通信资源。
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await _busLock.WaitAsync();
        try
        {
            await DisposeConnectionAsync();
        }
        finally
        {
            _busLock.Release();
        }

        _busLock.Dispose();
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (State == ConnectionState.Connected && _master is not null && (_tcpClient?.Connected == true || _options?.UseSimulation == true))
            return;

        bool autoReconnectEnabled = _options?.AutoReconnect ?? false;
        if (!autoReconnectEnabled && State != ConnectionState.Connecting)
        {
            throw new InvalidOperationException("通信已断开，且自动重连已关闭。请手动点击「连接」按钮重新建立连接。");
        }

        Debug.WriteLine($"[Modbus] EnsureConnectedAsync: State={State}, 尝试自动重连...");
        SetState(ConnectionState.Reconnecting);
        await ConnectAsync(_options!, cancellationToken);
    }

    private Task DisposeConnectionAsync()
    {
        (_master as IDisposable)?.Dispose();
        _tcpClient?.Dispose();
        _master = null;
        _tcpClient = null;
        return Task.CompletedTask;
    }

    private DeviceSnapshot CreateSimulationSnapshot()
    {
        var seconds = (DateTime.Now - _startedAt).TotalSeconds;
        var temp1 = 34 + Math.Min(seconds * 0.85, 185) + Math.Sin(seconds / 5) * 1.8;
        var temp2 = 32 + Math.Min(seconds * 0.8, 175) + Math.Cos(seconds / 6) * 1.4;
        var pressure = Math.Max(80, 1008 - seconds * 2.8 + Math.Sin(seconds / 8) * 18);

        _simRegisters[_options.TemperatureZone1Address] = (ushort)(temp1 / _options.TemperatureScale);
        _simRegisters[_options.TemperatureZone2Address] = (ushort)(temp2 / _options.TemperatureScale);
        _simRegisters[_options.VacuumPressureAddress] = (ushort)(pressure / _options.PressureScale);
        _simRegisters[_options.RunStateAddress] = (ushort)DeviceRunState.Running;
        _simRegisters[_options.ProcessSecondsAddress] = (ushort)(seconds);

        return new DeviceSnapshot
        {
            Timestamp = DateTime.Now,
            RunState = State == ConnectionState.Connected ? DeviceRunState.Running : DeviceRunState.Offline,
            DoorClosed = true,
            LiquidLevel = 80,
            WaterFlow = 1.2,
            PlatformPosition = 16.5,
            VacuumPressure = pressure,
            TemperatureRate = 0.82,
            ProcessElapsed = TimeSpan.FromSeconds(seconds),
            TemperatureZones =
            [
                new TemperatureZoneSnapshot { ZoneNo = 1, ActualTemperature = temp1, TargetTemperature = 185 },
                new TemperatureZoneSnapshot { ZoneNo = 2, ActualTemperature = temp2, TargetTemperature = 180 }
            ]
        };
    }

    private static DeviceRunState ToRunState(ushort value)
        => value switch
        {
            1 => DeviceRunState.Idle,
            2 => DeviceRunState.Ready,
            3 => DeviceRunState.Running,
            4 => DeviceRunState.Paused,
            5 => DeviceRunState.Stopping,
            6 => DeviceRunState.FaultStopped,
            7 => DeviceRunState.Maintenance,
            _ => DeviceRunState.Offline
        };

    private void SetState(ConnectionState state)
    {
        if (State == state)
            return;

        State = state;
        ConnectionStateChanged?.Invoke(this, state);
    }
}
