using VPS.Core.Enums;
using VPS.Core.Models;

namespace VPS.Core.Interfaces;

/// <summary>
/// 用户服务接口，负责当前用户信息和权限判断。
/// </summary>
public interface IUserService
{
    /// <summary>当前登录用户。</summary>
    UserAccount CurrentUser { get; }
    /// <summary>判断当前用户是否具备指定权限。</summary>
    bool HasPermission(UserRole requiredRole);
}
