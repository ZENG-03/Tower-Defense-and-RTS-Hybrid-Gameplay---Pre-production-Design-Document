using UnityEngine;
using System.Linq;

namespace TD_RTS.Core
{
    /// <summary>
    /// 启动期校验工具：
    /// 1. 扫描场景中所有 Unit，若仍使用过时枚举值 Infantry（别名）则打印警告。
    /// 2. 统计各类型单位数量（用于调试观察初始分布）。
    /// 可放置在一个空物体上（如 _Bootstrap）或挂在 GameManager 所在对象上。
    /// </summary>
    public class StartupValidation : MonoBehaviour
    {
        [Tooltip("启动后是否自动执行校验")] public bool runOnStart = true;
        [Tooltip("是否输出单位统计")] public bool logUnitSummary = true;
        [Tooltip("是否输出扩展系统校验")] public bool extendedChecks = true;
        [Tooltip("是否在控制台输出结构化(JSON-like)摘要")] public bool structuredLog = true;

        private void Start()
        {
            if (runOnStart) RunValidation();
        }

        [ContextMenu("Run Validation Now")]
        public void RunValidation()
        {
            var units = FindObjectsOfType<TD_RTS.Core.Unit>();
            var groups = units.GroupBy(u => u.unitType).Select(g => $"{g.Key}:{g.Count()}").ToArray();
            if (logUnitSummary)
            {
                Debug.Log($"[StartupValidation] 当前单位统计 => {string.Join(", ", groups)} (Infantry 已完全移除，无需扫描)");
            }
            if(!extendedChecks) return;
            // 关键系统存在性
            var vision = FindObjectOfType<VisionSystem>();
            var fow = FindObjectOfType<FogOfWarSystem>();
            var batch = FindObjectOfType<BatchProductionSystem>();
            var ai = FindObjectOfType<AIManager>();
            // Role 数据
            var roleInfos = Resources.LoadAll<UnitRoleInfo>("UnitRoles");
            if(roleInfos == null || roleInfos.Length == 0)
                Debug.LogWarning("[StartupValidation] 警告: 未找到任何 UnitRoleInfo 资产 (Resources/UnitRoles)，建议尽快生成默认模板。");
            // Batch 配置检查
            if(batch != null)
            {
                if(batch.enableEfficiencyDiminish && batch.efficiencyDecayPerBatch < 0.4f)
                    Debug.LogWarning($"[StartupValidation] BatchProductionSystem 效率衰减系数过低({batch.efficiencyDecayPerBatch}) 可能导致过度惩罚。");
                if(batch.applyDiminishOnlyWhenMassBatch && batch.massBatchThreshold < 2)
                    Debug.LogWarning("[StartupValidation] massBatchThreshold < 2 几乎等于始终触发递减，建议 >=2。");
            }
            // AI 基线检查
            if(ai != null)
            {
                if(ai.desiredScouts <=0 || ai.desiredLightTanks<=0 || ai.desiredHeavyTanks<=0)
                    Debug.LogWarning($"[StartupValidation] AIManager 期望编制存在非正值: Scouts={ai.desiredScouts} Light={ai.desiredLightTanks} Heavy={ai.desiredHeavyTanks}");
            }
            // 系统缺失提示
            if(vision==null) Debug.LogWarning("[StartupValidation] 未找到 VisionSystem，视野事件/可见判定将不可用。");
            if(fow==null) Debug.LogWarning("[StartupValidation] 未找到 FogOfWarSystem，FOW 贴图与探索逻辑将缺失。");
            if(batch==null) Debug.Log("[StartupValidation] 未挂载 BatchProductionSystem (如果当前场景不需要批量暴兵可忽略)。");
            if(ai==null) Debug.LogWarning("[StartupValidation] 未找到 AIManager，AI 行为/战术不会执行。");
            if(structuredLog)
            {
                string summary = $"{{Units:'{string.Join(";", groups)}',Vision:{(vision!=null).ToString().ToLower()},FOW:{(fow!=null).ToString().ToLower()},Batch:{(batch!=null).ToString().ToLower()},AI:{(ai!=null).ToString().ToLower()},RoleInfoCount:{(roleInfos?.Length??0)} }}";
                Debug.Log($"[StartupValidation] Summary {summary}");
            }
        }
    }
}
