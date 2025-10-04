using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// AI 行为调参 ScriptableObject
    /// - 用于在编辑器中统一调整 AI 的各类参数（进攻、维修、建造评分等）
    /// - 由 AIBehaviorController / 其它系统读取以覆盖 Inspector 中的默认值
    /// </summary>
    [CreateAssetMenu(fileName = "AIBehaviorTuning", menuName = "TD_RTS/AI/BehaviorTuning", order = 10)]
    public class AIBehaviorTuning : ScriptableObject
    {
        [Header("Attack Scoring (Building Type -> Score)")]
        [Tooltip("针对不同建筑类型的优先攻击评分，编辑器可填充以覆盖默认值")]
        public List<BuildingTypeScore> buildingScores = new();

        [Header("Repair Priority Weights (Building Type -> Weight)")]
        [Tooltip("维修优先级权重，值越高表示优先修理")]
        public List<BuildingTypeWeight> repairWeights = new();

        [Header("Building Costs (override)")]
        [Tooltip("用于覆盖默认建造费用（AI 内部使用）")]
        public List<BuildingTypeCost> buildingCosts = new();

        [Header("Attack Parameters")]
        [Tooltip("发起进攻时的最小部队规模（AI 建议值，可被覆盖）")]
        public int minAttackForce = 6; public float attackCooldown = 25f; public float regroupDistanceThreshold = 12f; public float attackSpreadRadius = 4f;
        [Tooltip("平均生命比(当前总HP/初始总HP) 低于该值触发撤退")] public float retreatHealthRatioThreshold = 0.45f;
        [Tooltip("存活单位比例(当前存活数/初始数) 低于该值触发撤退")] public float retreatSurvivalRatioThreshold = 0.5f;
        [Tooltip("撤退后强制冷却附加秒数（在 attackCooldown 基础上）")] public float retreatExtraCooldown = 10f;
        [Tooltip("攻击中目标检查间隔(秒)")] public float targetRefreshInterval = 3f;

        [Header("Outpost Placement Radius Range")] [Tooltip("前哨站候选半径范围")]
        public float outpostMinRadius = 10f; public float outpostMaxRadius = 20f;

        [Header("Build Constraints")]
        [Tooltip("建筑之间的最小间隔，用于避免重叠建造")]
        public float buildingMinSeparation = 3f;

        [Header("Repair / Assign Parameters")]
        [Tooltip("维修任务重新分配间隔（秒）")]
        public float repairReassignInterval = 5f; public int maxEngineersPerBuilding = 2; public float repairStartDistance = 1.5f;

        [Header("建造候选点评分参数")]
        [Tooltip("用于建造位置评分的采样数量与权重")]
        public int buildCandidateSamples = 8; public float resourceProximityWeight = 2f; public float defenseCoverageWeight = 1.2f; public float enemyThreatWeight = 1.5f; public float distancePenaltyWeight = 0.6f; public float defenseScanRadius = 10f; public float resourceScanRadius = 8f;

        [Header("占领/编队参数")]
        public int captureGroupSize = 3; public float formationSpacing = 1.2f; public float groupWaypointReachDist = 0.35f; public float regroupCheckInterval = 1.5f; public float hpCheckInterval = 1.5f;

        [Header("路径阻塞检测参数")]
        [Tooltip("寻路阻塞判定相关参数")]
        public float pathStuckTime = 2.5f; public float pathStuckMinProgress = 0.2f; public float pathRepathCooldown = 1.0f;
        [Header("多层编队半径")] public float heavyRingRadius = 2.5f; public float lightRingRadius = 3.5f; public float scoutRingRadius = 4.5f; public float airRingRadius = 5f;
        [Header("目标切换因子")] [Tooltip("若敌方单位威胁值 > 建筑价值 * 该因子，则切换聚焦单位群")]
        public float targetSwitchThreatFactor = 1.2f;

        [Header("调试显示开关")]
        [Tooltip("是否在运行时显示调试 HUD")]
        public bool enableUIDebug = true; public bool enableEventLog = true; public bool enableGizmos = true; public int maxEventLogEntries = 120; public int maxGizmoPoints = 64;
        [Header("Gizmos 配色")] public Color buildScoreLow = new Color(0,0.4f,0,0.5f); public Color buildScoreHigh = new Color(0,1f,0,0.9f); public Color captureScoreColor = new Color(0.2f,0.6f,1f,0.8f);
        [Header("可视化平滑设置")] [Tooltip("幸存率曲线的滑动平均窗口大小（采样点数），1 为无平滑")]
        public int survivalSmoothingWindow = 3;

        [System.Serializable] public class BuildingTypeScore { public Building.BuildingType type; public int score = 10; }
        [System.Serializable] public class BuildingTypeWeight { public Building.BuildingType type; public float weight = 1f; }
        [System.Serializable] public class BuildingTypeCost { public Building.BuildingType type; public int cost = 100; }

        public int GetScore(Building.BuildingType t)
        {
            for (int i = 0; i < buildingScores.Count; i++) if (buildingScores[i].type == t) return buildingScores[i].score;
            // fallback defaults (mirrors previous hardcoded)
            return t switch
            {
                Building.BuildingType.Headquarters => 100,
                Building.BuildingType.Factory => 80,
                Building.BuildingType.Barracks => 70,
                Building.BuildingType.CannonTower => 60,
                Building.BuildingType.AAGun => 55,
                Building.BuildingType.ResourcePoint => 40,
                Building.BuildingType.Outpost => 35,
                Building.BuildingType.TechPointNode => 30,
                _ => 10
            };
        }
        public float GetRepairWeight(Building.BuildingType t)
        {
            for (int i = 0; i < repairWeights.Count; i++) if (repairWeights[i].type == t) return repairWeights[i].weight;
            // default heavier weight for critical infra
            return t switch
            {
                Building.BuildingType.Headquarters => 5f,
                Building.BuildingType.Factory => 4f,
                Building.BuildingType.Barracks => 3.5f,
                Building.BuildingType.CannonTower => 2.5f,
                Building.BuildingType.AAGun => 2.3f,
                Building.BuildingType.ResourcePoint => 1.8f,
                Building.BuildingType.Outpost => 1.5f,
                Building.BuildingType.TechPointNode => 1.4f,
                _ => 1f
            };
        }
        public int GetCost(Building.BuildingType t)
        {
            for (int i = 0; i < buildingCosts.Count; i++) if (buildingCosts[i].type == t) return buildingCosts[i].cost;
            // fallback previous hardcoded logic
            return t switch
            {
                Building.BuildingType.Barracks => 200,
                Building.BuildingType.Factory => 400,
                Building.BuildingType.CannonTower => 150,
                Building.BuildingType.AAGun => 200,
                Building.BuildingType.Headquarters => 0,
                Building.BuildingType.Outpost => 180,
                Building.BuildingType.ResourcePoint => 120,
                Building.BuildingType.TechPointNode => 160,
                _ => 100
            };
        }
    }
}
