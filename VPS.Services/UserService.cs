using VPS.Core.Enums;
using VPS.Core.Interfaces;
using VPS.Core.Models;

namespace VPS.Services;

/// <summary>
/// 用户服务，提供当前登录用户和权限判断能力。
/// </summary>
public sealed class UserService : IUserService
{
    /// <summary>
    /// 当前登录用户。
    /// </summary>
    public UserAccount CurrentUser { get; } = new()
    {
        Id = 1,
        Username = "Operator",
        Role = UserRole.Operator,
        IsActive = true
    };

    /// <summary>
    /// 判断当前用户是否满足指定权限等级。
    /// </summary>
    public bool HasPermission(UserRole requiredRole)
        => CurrentUser.IsActive && CurrentUser.Role >= requiredRole;
}
