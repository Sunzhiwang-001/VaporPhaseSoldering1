using VPS.Core.Models;

namespace VPS.Communication.Mapping;

/// <summary>
/// PLC 寄存器映射表，包含轮询分组和业务字段地址定义。
/// </summary>
public sealed class RegisterMap
{
    /// <summary>
    /// 轮询分组列表。
    /// </summary>
    public List<PollGroup> PollGroups { get; } = [];

    /// <summary>
    /// 业务字段到寄存器定义的映射。
    /// </summary>
    public Dictionary<string, RegisterField> FieldMap { get; } = [];

    /// <summary>
    /// 添加一个轮询分组。
    /// </summary>
    public void AddPollGroup(PollGroup group) => PollGroups.Add(group);

    /// <summary>
    /// 添加或更新一个业务字段映射。
    /// </summary>
    public void AddField(string fieldName, RegisterField field)
    {
        field.FieldName = string.IsNullOrWhiteSpace(field.FieldName) ? fieldName : field.FieldName;
        FieldMap[fieldName] = field;
    }
}
