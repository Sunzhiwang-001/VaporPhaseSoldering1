using VPS.Core.Enums;
using VPS.Core.Models;

namespace VPS.Communication.Mapping;

/// <summary>
/// 默认寄存器映射提供器，用于在 PLC 点表未最终冻结前提供基础映射。
/// </summary>
public sealed class RegisterMapProvider
{
    /// <summary>
    /// 获取默认寄存器点位列表。
    /// </summary>
    public IReadOnlyList<RegisterPoint> GetDefaultPoints()
    {
        return
        [
            new RegisterPoint { Key = "TemperatureZone1", Address = 0, Length = 2, Scale = 0.1, Unit = "C" },
            new RegisterPoint { Key = "PlatformPosition", Address = 10, Length = 2, Scale = 0.1, Unit = "mm" },
            new RegisterPoint { Key = "LiquidLevel", Address = 20, Length = 1, Scale = 0.1, Unit = "%" },
            new RegisterPoint { Key = "WaterFlow", Address = 21, Length = 1, Scale = 0.1, Unit = "L/min" }
        ];
    }

    /// <summary>
    /// 创建默认寄存器映射。
    /// </summary>
    public RegisterMap CreateDefaultMap()
    {
        var map = new RegisterMap();

        // Easy523Realtime 当前覆盖实时监控所需的温度、压力、状态和基础 IO 点位。
        map.AddPollGroup(new PollGroup
        {
            Name = "Easy523Realtime",
            StartAddress = 0,
            Count = 32,
            PollIntervalMs = 500
        });

        map.AddField("TemperatureZone1", new RegisterField { Address = 0, Type = DataType.UInt16, Scale = 0.1 });
        map.AddField("TemperatureZone2", new RegisterField { Address = 2, Type = DataType.UInt16, Scale = 0.1 });
        map.AddField("VacuumPressure", new RegisterField { Address = 4, Type = DataType.UInt16, Scale = 1.0 });
        map.AddField("RunState", new RegisterField { Address = 10, Type = DataType.UInt16 });
        map.AddField("ProcessSeconds", new RegisterField { Address = 11, Type = DataType.UInt16 });
        map.AddField("PlatformPosition", new RegisterField { Address = 12, Type = DataType.UInt16, Scale = 0.1 });
        map.AddField("LiquidLevel", new RegisterField { Address = 20, Type = DataType.UInt16, Scale = 0.1 });
        map.AddField("WaterFlow", new RegisterField { Address = 21, Type = DataType.UInt16, Scale = 0.1 });
        map.AddField("DoorClosed", new RegisterField { Address = 22, Type = DataType.Bool, BitIndex = 0 });
        map.AddField("HeaterOn", new RegisterField { Address = 22, Type = DataType.Bool, BitIndex = 1 });
        map.AddField("PumpOn", new RegisterField { Address = 22, Type = DataType.Bool, BitIndex = 2 });
        map.AddField("ValveOpen", new RegisterField { Address = 22, Type = DataType.Bool, BitIndex = 3 });

        return map;
    }
}
