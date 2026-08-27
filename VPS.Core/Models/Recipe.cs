namespace VPS.Core.Models;

/// <summary>
/// 工艺配方，包含配方基本信息和多段工艺步骤。
/// </summary>
public sealed class Recipe
{
    /// <summary>配方编号。</summary>
    public long Id { get; set; }
    /// <summary>配方名称。</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>配方说明。</summary>
    public string Description { get; set; } = string.Empty;
    /// <summary>创建时间。</summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    /// <summary>更新时间。</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    /// <summary>工艺步骤集合。</summary>
    public List<RecipeStep> Steps { get; set; } = [];
}
