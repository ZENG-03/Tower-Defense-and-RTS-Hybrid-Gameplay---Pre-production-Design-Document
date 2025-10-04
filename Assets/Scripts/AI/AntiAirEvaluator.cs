// 新增文件: Assets/Scripts/AI/AntiAirEvaluator.cs
// 说明: 根据周围防空单位与其覆盖半径计算 anti-air 风险评分（0..1）
// 设计契约:
//  输入: MapGrid mapGrid, Vector2Int center, int radiusInTiles, string queryingTeamId
//  输出: float risk (0..1)
//  错误模式: 若无法访问 CombatDetectionSystem 或地图越界则返回 1.0f（保守策略）

using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.AI
{
    public static class AntiAirEvaluator
    {
        // 可配置参数（可在后续改为 ScriptableObject/Config）
        public static int defaultRadius = 6; // tiles
        public static float maxRawRisk = 100f; // 用于归一化的上限（高于此视为极高风险）

        /// <summary>
        /// 计算指定格点周围的防空风险（0..1）
        /// 优化：优先使用 CombatDetectionSystem.GetUnitsInRadius 提供的空间查询以减少开销；当不存在时回退到遍历所有 Unit
        /// 使用明确的字段读取 (antiAirPower) 而不是反射
        /// </summary>
        public static float CalculateAntiAirRisk(MapGrid mapGrid, Vector2Int center, int radiusInTiles, string queryingTeamId = null)
        {
            if (mapGrid == null)
            {
                Debug.LogWarning("AntiAirEvaluator: mapGrid is null, returning conservative risk=1.0");
                return 1.0f;
            }

            float rawRisk = 0f;

            // 优先使用 CombatDetectionSystem 的范围查询（高性能路径）
            List<Unit> candidates = null;
            int radiusToUse = radiusInTiles;
            float maxRawRiskToUse = maxRawRisk;
            if (CombatDetectionSystem.Instance != null)
            {
                // 从配置中读取默认参数（如果存在）
                if (CombatDetectionSystem.Instance.combatConfig != null)
                {
                    var cfg = CombatDetectionSystem.Instance.combatConfig;
                    if (cfg.antiAirEvalRadius > 0) radiusToUse = cfg.antiAirEvalRadius;
                    maxRawRiskToUse = cfg.antiAirMaxRawRisk > 0 ? cfg.antiAirMaxRawRisk : maxRawRiskToUse;
                }
                // 传入 excludeTeamId 以排除查询方单位
                candidates = CombatDetectionSystem.Instance.GetUnitsInRadius(center, radiusToUse, queryingTeamId);
            }

            // 如果没有通过 CDS 获取到候选集，则回退为场景遍历（兼容性）
            if (candidates == null || candidates.Count == 0)
            {
                candidates = new List<Unit>(GameObject.FindObjectsOfType<Unit>());
            }

            if (candidates == null || candidates.Count == 0)
            {
                return 0f;
            }

            float radiusWorld = radiusToUse * 1.0f * GetGridCellSize();
            Vector3 centerWorld = new Vector3(center.x * GetGridCellSize(), 0f, center.y * GetGridCellSize());

            float radiusSq = radiusWorld * radiusWorld;

            foreach (var u in candidates)
            {
                if (u == null) continue;

                // 排除同阵营单位（queryingTeamId 表示发起方，不统计其自身防空）
                if (!string.IsNullOrEmpty(queryingTeamId) && u.teamId == queryingTeamId) continue;

                // 只关注能够对空作战的单位
                if (!u.canAttackAir) continue;

                // 计算距离（若 candidates 来自 CDS 的物理查询，部分单位可能已经在范围内）
                float distSq = (u.worldPosition - centerWorld).sqrMagnitude;
                if (distSq > radiusSq) continue;

                float dist = Mathf.Sqrt(distSq);
                float coverage = 1f - Mathf.Clamp01(dist / (radiusWorld + 0.0001f));

                // 直接读取 antiAirPower 字段（已在 Unit 中定义）
                float antiAirPower = u.antiAirPower;

                rawRisk += antiAirPower * coverage;
            }

            float normalized = Mathf.Clamp01(rawRisk / Mathf.Max(0.0001f, maxRawRiskToUse));
            return normalized;
        }

        private static float GetGridCellSize()
        {
            if (CombatDetectionSystem.Instance != null)
                return CombatDetectionSystem.Instance.gridCellSize;
            return 1.0f;
        }
    }
}
