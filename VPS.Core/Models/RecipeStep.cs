namespace VPS.Core.Models;

/// <summary>
/// 配方工艺步骤，描述单段温度、时间和执行机构参数。
/// </summary>
public sealed class RecipeStep
{
    /// <summary>步骤顺序。</summary>
    public int Order { get; set; }
    /// <summary>步骤名称。</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>目标温度。</summary>
    public double TargetTemperature { get; set; }
    /// <summary>持续时间。</summary>
    public TimeSpan Duration { get; set; }
    /// <summary>升温速率。</summary>
    public double RampRate { get; set; }
    /// <summary>是否启用泵。</summary>
    public bool EnablePump { get; set; }
    /// <summary>是否启用阀门。</summary>
    public bool EnableValve { get; set; }
}
