using SQLite;

namespace VPS.DataAccess.Database.Entities;

/// <summary>
/// 配方步骤表实体，用于保存配方每一段工艺参数。
/// </summary>
public sealed class RecipeStepEntity
{
    /// <summary>
    /// 步骤主键。
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public long Id { get; set; }

    /// <summary>
    /// 所属配方主键。
    /// </summary>
    [Indexed]
    public long RecipeId { get; set; }

    /// <summary>
    /// 步骤序号。
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// 步骤名称。
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 目标温度。
    /// </summary>
    public double TargetTemperature { get; set; }

    /// <summary>
    /// 持续时长（秒）。
    /// </summary>
    public double DurationSeconds { get; set; }

    /// <summary>
    /// 升温速率。
    /// </summary>
    public double RampRate { get; set; }

    /// <summary>
    /// 是否开启泵。
    /// </summary>
    public bool EnablePump { get; set; }

    /// <summary>
    /// 是否开启阀。
    /// </summary>
    public bool EnableValve { get; set; }
}
