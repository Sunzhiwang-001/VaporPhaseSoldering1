using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.ViewModels;

/// <summary>
/// 配方管理页面 ViewModel。
/// </summary>
public sealed class RecipeViewModel : ViewModelBase
{
    private readonly IRecipeService _recipeService;

    /// <summary>
    /// 初始化配方服务引用。
    /// </summary>
    public RecipeViewModel(IRecipeService recipeService)
    {
        _recipeService = recipeService;
    }

    /// <summary>
    /// 加载全部配方。
    /// </summary>
    public Task<IReadOnlyList<Recipe>> LoadAsync(CancellationToken cancellationToken)
        => _recipeService.GetAllAsync(cancellationToken);
}
