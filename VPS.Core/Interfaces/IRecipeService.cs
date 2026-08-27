using VPS.Core.Models;

namespace VPS.Core.Interfaces;

/// <summary>
/// 配方服务接口，负责配方数据的查询、保存和删除。
/// </summary>
public interface IRecipeService
{
    /// <summary>获取全部配方。</summary>
    Task<IReadOnlyList<Recipe>> GetAllAsync(CancellationToken cancellationToken);
    /// <summary>按编号获取单个配方。</summary>
    Task<Recipe?> GetAsync(long id, CancellationToken cancellationToken);
    /// <summary>保存配方。</summary>
    Task SaveAsync(Recipe recipe, CancellationToken cancellationToken);
    /// <summary>删除指定配方。</summary>
    Task DeleteAsync(long id, CancellationToken cancellationToken);
}
