namespace VPS.Core.Enums;

/// <summary>
/// 用户权限角色。
/// </summary>
public enum UserRole
{
    /// <summary>
    /// 无权限或未登录。
    /// </summary>
    None = 0,

    /// <summary>
    /// 操作员权限。
    /// </summary>
    Operator = 1,

    /// <summary>
    /// 工程师权限。
    /// </summary>
    Engineer = 2,

    /// <summary>
    /// 管理员权限。
    /// </summary>
    Admin = 3
}
