using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.Services;

/// <summary>
/// 工艺配方服务，提供配方的查询、保存和删除能力。
/// </summary>
public sealed class RecipeService : IRecipeService
{
    private readonly List<Recipe> _recipes = [];

    /// <summary>
    /// 获取全部配方。
    /// </summary>
    public Task<IReadOnlyList<Recipe>> GetAllAsync(CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Recipe>>(_recipes.ToList());

    /// <summary>
    /// 按主键获取单个配方。
    /// </summary>
    public Task<Recipe?> GetAsync(long id, CancellationToken cancellationToken)
        => Task.FromResult(_recipes.FirstOrDefault(x => x.Id == id));

    /// <summary>
    /// 新增或更新配方。
    /// </summary>
    public Task SaveAsync(Recipe recipe, CancellationToken cancellationToken)
    {
        if (recipe.Id == 0)
            recipe.Id = _recipes.Count + 1;

        _recipes.RemoveAll(x => x.Id == recipe.Id);
        recipe.UpdatedAt = DateTime.Now;
        _recipes.Add(recipe);
        return Task.CompletedTask;
    }

    /// <summary>
    /// 删除指定配方。
    /// </summary>
    public Task DeleteAsync(long id, CancellationToken cancellationToken)
    {
        _recipes.RemoveAll(x => x.Id == id);
        return Task.CompletedTask;
    }
}
