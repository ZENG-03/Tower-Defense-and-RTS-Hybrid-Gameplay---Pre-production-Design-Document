using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 游戏层级统一管理 - 避免硬编码LayerMask
    /// </summary>
    public static class GameLayers
    {
        // 基础层级定义
        public const int Default = 0;
        public const int TransparentFX = 1;
        public const int IgnoreRaycast = 2;
        public const int Water = 4;
        public const int UI = 5;
        
        // 游戏专用层级
        public const int Ground = 8;
        public const int Units = 9;
        public const int Buildings = 10;
        public const int Projectiles = 11;
        public const int Obstacles = 12;
        public const int Resources = 13;
        public const int AirUnits = 14;
        public const int Terrain = 15;
        public const int Destructible = 16;
        public const int Interactive = 17;
        public const int Effects = 18;
        public const int Triggers = 19;
        public const int Debug = 20;
        
        // 预定义的LayerMask组合
        public static readonly LayerMask UnitLayerMask = 1 << Units;
        public static readonly LayerMask BuildingLayerMask = 1 << Buildings;
        public static readonly LayerMask ProjectileLayerMask = 1 << Projectiles;
        public static readonly LayerMask ObstacleLayerMask = 1 << Obstacles;
        public static readonly LayerMask ResourceLayerMask = 1 << Resources;
        public static readonly LayerMask AirUnitLayerMask = 1 << AirUnits;
        public static readonly LayerMask TerrainLayerMask = 1 << Terrain;
        public static readonly LayerMask DestructibleLayerMask = 1 << Destructible;
        public static readonly LayerMask InteractiveLayerMask = 1 << Interactive;
        public static readonly LayerMask EffectLayerMask = 1 << Effects;
        public static readonly LayerMask TriggerLayerMask = 1 << Triggers;
        
        // 组合LayerMask
        public static readonly LayerMask AllUnitsMask = UnitLayerMask | AirUnitLayerMask;
        public static readonly LayerMask AllBuildingsMask = BuildingLayerMask | DestructibleLayerMask;
        public static readonly LayerMask AllObstaclesMask = ObstacleLayerMask | TerrainLayerMask | BuildingLayerMask;
        public static readonly LayerMask AllInteractiveMask = InteractiveLayerMask | BuildingLayerMask | ResourceLayerMask;
        public static readonly LayerMask GroundObstaclesMask = ObstacleLayerMask | TerrainLayerMask;
        public static readonly LayerMask AirObstaclesMask = ObstacleLayerMask; // 空中单位只受特定障碍物影响
        
        // 检测专用LayerMask
        public static readonly LayerMask CombatDetectionMask = AllUnitsMask | AllBuildingsMask;
        public static readonly LayerMask PathfindingMask = AllObstaclesMask;
        public static readonly LayerMask LineOfSightMask = AllObstaclesMask | AllBuildingsMask;
        public static readonly LayerMask InteractionMask = AllInteractiveMask;
        
        /// <summary>
        /// 获取指定层级的LayerMask
        /// </summary>
        public static LayerMask GetLayerMask(int layer)
        {
            return 1 << layer;
        }
        
        /// <summary>
        /// 获取多个层级的LayerMask
        /// </summary>
        public static LayerMask GetLayerMask(params int[] layers)
        {
            LayerMask mask = 0;
            foreach (int layer in layers)
            {
                mask |= 1 << layer;
            }
            return mask;
        }
        
        /// <summary>
        /// 检查LayerMask是否包含指定层级
        /// </summary>
        public static bool ContainsLayer(LayerMask mask, int layer)
        {
            return (mask & (1 << layer)) != 0;
        }
        
        /// <summary>
        /// 添加层级到LayerMask
        /// </summary>
        public static LayerMask AddLayer(LayerMask mask, int layer)
        {
            return mask | (1 << layer);
        }
        
        /// <summary>
        /// 从LayerMask移除层级
        /// </summary>
        public static LayerMask RemoveLayer(LayerMask mask, int layer)
        {
            return mask & ~(1 << layer);
        }
        
        /// <summary>
        /// 获取层级名称
        /// </summary>
        public static string GetLayerName(int layer)
        {
            return LayerMask.LayerToName(layer);
        }
        
        /// <summary>
        /// 验证层级是否已正确设置
        /// </summary>
        public static bool ValidateLayers()
        {
            bool isValid = true;
            
            // 检查关键层级是否存在
            string[] requiredLayers = {
                "Units", "Buildings", "Projectiles", "Obstacles", 
                "Resources", "AirUnits", "Terrain", "Destructible"
            };
            
            foreach (string layerName in requiredLayers)
            {
                int layer = LayerMask.NameToLayer(layerName);
                if (layer == -1)
                {
                    Debug.LogError($"GameLayers: 缺少必需的层级 '{layerName}'");
                    isValid = false;
                }
            }
            
            return isValid;
        }
        
        /// <summary>
        /// 获取层级配置信息
        /// </summary>
        public static string GetLayerInfo()
        {
            var info = new System.Text.StringBuilder();
            info.AppendLine("=== 游戏层级配置 ===");
            
            int[] gameLayers = { Units, Buildings, Projectiles, Obstacles, Resources, AirUnits, Terrain, Destructible };
            string[] layerNames = { "Units", "Buildings", "Projectiles", "Obstacles", "Resources", "AirUnits", "Terrain", "Destructible" };
            
            for (int i = 0; i < gameLayers.Length; i++)
            {
                string actualName = LayerMask.LayerToName(gameLayers[i]);
                info.AppendLine($"Layer {gameLayers[i]}: {layerNames[i]} (实际: {actualName})");
            }
            
            return info.ToString();
        }
    }
    
    /// <summary>
    /// 层级配置数据 - 用于运行时配置
    /// </summary>
    [System.Serializable]
    public class LayerConfig
    {
        [Header("基础层级")]
        public int groundLayer = GameLayers.Ground;
        public int unitsLayer = GameLayers.Units;
        public int buildingsLayer = GameLayers.Buildings;
        public int projectilesLayer = GameLayers.Projectiles;
        public int obstaclesLayer = GameLayers.Obstacles;
        public int resourcesLayer = GameLayers.Resources;
        public int airUnitsLayer = GameLayers.AirUnits;
        public int terrainLayer = GameLayers.Terrain;
        public int destructibleLayer = GameLayers.Destructible;
        public int interactiveLayer = GameLayers.Interactive;
        public int effectsLayer = GameLayers.Effects;
        public int triggersLayer = GameLayers.Triggers;
        public int debugLayer = GameLayers.Debug;
        
        [Header("检测配置")]
        public LayerMask combatDetectionMask = GameLayers.CombatDetectionMask;
        public LayerMask pathfindingMask = GameLayers.PathfindingMask;
        public LayerMask lineOfSightMask = GameLayers.LineOfSightMask;
        public LayerMask interactionMask = GameLayers.InteractionMask;
        
        /// <summary>
        /// 应用配置到GameLayers
        /// </summary>
        public void ApplyConfig()
        {
            // 这里可以动态更新GameLayers的静态值
            // 注意：由于GameLayers是静态类，实际应用中可能需要重新设计
            Debug.Log("LayerConfig: 配置已应用");
        }
        
        /// <summary>
        /// 重置为默认值
        /// </summary>
        public void ResetToDefaults()
        {
            groundLayer = GameLayers.Ground;
            unitsLayer = GameLayers.Units;
            buildingsLayer = GameLayers.Buildings;
            projectilesLayer = GameLayers.Projectiles;
            obstaclesLayer = GameLayers.Obstacles;
            resourcesLayer = GameLayers.Resources;
            airUnitsLayer = GameLayers.AirUnits;
            terrainLayer = GameLayers.Terrain;
            destructibleLayer = GameLayers.Destructible;
            interactiveLayer = GameLayers.Interactive;
            effectsLayer = GameLayers.Effects;
            triggersLayer = GameLayers.Triggers;
            debugLayer = GameLayers.Debug;
            
            combatDetectionMask = GameLayers.CombatDetectionMask;
            pathfindingMask = GameLayers.PathfindingMask;
            lineOfSightMask = GameLayers.LineOfSightMask;
            interactionMask = GameLayers.InteractionMask;
        }
    }
}