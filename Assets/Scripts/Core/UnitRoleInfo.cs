using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 单位角色评分信息（供 UI/AI/策划面板展示）
    /// 放置路径: Resources/UnitRoles/ 便于运行时按类型加载。
    /// </summary>
    [CreateAssetMenu(fileName = "UnitRoleInfo", menuName = "Config/Unit Role Info", order = 10)]
    public class UnitRoleInfo : ScriptableObject
    {
        public Unit.UnitType unitType;
        [Tooltip("角色标签（侦察/主战/突击/支援等）")] public string role;
        [Tooltip("综合 DPS 评分 (相对值 0~? 越高输出越强)")] public float dpsScore;
        [Tooltip("耐久评分 (相对值 0~? 越高越肉)")] public float durabilityScore;
        [Tooltip("克制标签：本单位特别克制的类别或关键词（供未来 AI 打分）")] public string[] counterTags;
        [Tooltip("协同标签：与哪些标签/单位协同时收益提高") ] public string[] synergyTags;
    }
}
