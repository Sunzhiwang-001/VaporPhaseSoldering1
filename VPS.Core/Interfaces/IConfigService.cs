using VPS.Core.Models;

namespace VPS.Core.Interfaces;

/// <summary>
/// 配置服务接口，负责通信配置的加载与保存。
/// </summary>
public interface IConfigService
{
    /// <summary>当前通信配置。</summary>
    CommunicationOptions Communication { get; }
    /// <summary>从磁盘加载配置。</summary>
    Task LoadAsync(CancellationToken cancellationToken);
    /// <summary>保存通信配置。</summary>
    Task SaveCommunicationAsync(CommunicationOptions options, CancellationToken cancellationToken);
}
