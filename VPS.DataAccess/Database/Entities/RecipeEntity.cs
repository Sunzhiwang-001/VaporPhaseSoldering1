using SQLite;

namespace VPS.DataAccess.Database.Entities;

/// <summary>
/// 配方主表实体，用于持久化配方基础信息。
/// </summary>
public sealed class RecipeEntity
{
    /// <summary>
    /// 配方主键。
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public long Id { get; set; }

    /// <summary>
    /// 配方名称。
    /// </summary>
    [Indexed]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 配方描述。
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 创建时间。
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// 最后更新时间。
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
