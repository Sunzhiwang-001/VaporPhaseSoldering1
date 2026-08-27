using SQLite;
using VPS.Core.Enums;

namespace VPS.Core.Models;

/// <summary>
/// 用户账户信息，用于权限控制和操作日志追溯。
/// </summary>
public sealed class UserAccount
{
    /// <summary>用户编号。</summary>
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    /// <summary>用户名。</summary>
    public string Username { get; set; } = string.Empty;
    /// <summary>密码哈希。</summary>
    public string PasswordHash { get; set; } = string.Empty;
    /// <summary>用户角色。</summary>
    public UserRole Role { get; set; } = UserRole.None;
    /// <summary>账户是否启用。</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>创建时间。</summary>
    public DateTime CreatedTime { get; set; } = DateTime.Now;
    /// <summary>最后登录时间。</summary>
    public DateTime? LastLoginTime { get; set; }
}
