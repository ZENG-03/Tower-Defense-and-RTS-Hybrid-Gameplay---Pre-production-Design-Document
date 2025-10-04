using System.Collections.Generic;
using UnityEngine;

namespace LevelEditor
{
    /// <summary>
    /// 关卡数据类
    /// 存储关卡的所有信息，包括地图、敌人、资源点等
    /// </summary>
    [System.Serializable]
    public class LevelData
    {
        [Header("关卡基本信息")]
        public string levelName = "New Level";
        public int difficulty = 0; // 0=简单, 1=普通, 2=困难, 3=地狱
        public int mapWidth = 20;
        public int mapHeight = 20;
        
        [Header("关卡目标")]
        public int targetScore = 1000;
        public float timeLimit = 300f; // 5分钟
        public VictoryCondition victoryCondition = VictoryCondition.DestroyBase;
        
        [Header("地图数据")]
        public TileData[,] mapTiles;
        
        [Header("敌人配置")]
        public List<EnemyWaveData> enemyWaves = new List<EnemyWaveData>();
        
        [Header("资源点配置")]
        public List<ResourcePointData> resourcePoints = new List<ResourcePointData>();
        
        [Header("建筑配置")]
        public List<BuildingData> buildings = new List<BuildingData>();
        
        [Header("玩家起始配置")]
        public Vector2Int playerStartPosition = new Vector2Int(1, 1);
        public int initialGold = 1000;
        public int initialTechPoints = 100;
        
        [Header("AI配置")]
        public AIBehaviorData aiBehavior = new AIBehaviorData();
        
        /// <summary>
        /// 初始化关卡数据
        /// </summary>
        public void Initialize(int width, int height)
        {
            mapWidth = width;
            mapHeight = height;
            mapTiles = new TileData[width, height];
            
            // 初始化所有瓦片为空白
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    mapTiles[x, y] = new TileData();
                }
            }
            
            // 设置默认值
            enemyWaves.Clear();
            resourcePoints.Clear();
            buildings.Clear();
        }
        
        /// <summary>
        /// 设置瓦片数据
        /// </summary>
        public void SetTile(Vector2Int position, ObjectType objectType)
        {
            if (IsValidPosition(position))
            {
                mapTiles[position.x, position.y].objectType = objectType;
                mapTiles[position.x, position.y].position = position;
            }
        }
        
        /// <summary>
        /// 获取瓦片数据
        /// </summary>
        public ObjectType GetTile(Vector2Int position)
        {
            if (IsValidPosition(position))
            {
                return mapTiles[position.x, position.y].objectType;
            }
            return ObjectType.None;
        }
        
        /// <summary>
        /// 清除瓦片
        /// </summary>
        public void ClearTile(Vector2Int position)
        {
            if (IsValidPosition(position))
            {
                mapTiles[position.x, position.y].objectType = ObjectType.None;
            }
        }
        
        /// <summary>
        /// 检查位置是否有效
        /// </summary>
        bool IsValidPosition(Vector2Int position)
        {
            return position.x >= 0 && position.x < mapWidth && 
                   position.y >= 0 && position.y < mapHeight;
        }
        
        /// <summary>
        /// 添加敌人波次
        /// </summary>
        public void AddEnemyWave(EnemyWaveData waveData)
        {
            enemyWaves.Add(waveData);
        }
        
        /// <summary>
        /// 添加资源点
        /// </summary>
        public void AddResourcePoint(ResourcePointData resourceData)
        {
            resourcePoints.Add(resourceData);
        }
        
        /// <summary>
        /// 添加建筑
        /// </summary>
        public void AddBuilding(BuildingData buildingData)
        {
            buildings.Add(buildingData);
        }
        
        /// <summary>
        /// 验证关卡数据
        /// </summary>
        public bool ValidateLevel()
        {
            // 检查基本配置
            if (string.IsNullOrEmpty(levelName))
            {
                Debug.LogError("关卡名称不能为空！");
                return false;
            }
            
            if (mapWidth <= 0 || mapHeight <= 0)
            {
                Debug.LogError("地图尺寸必须大于0！");
                return false;
            }
            
            // 检查玩家起始位置
            if (!IsValidPosition(playerStartPosition))
            {
                Debug.LogError("玩家起始位置无效！");
                return false;
            }
            
            // 检查资源点
            foreach (var resourcePoint in resourcePoints)
            {
                if (!IsValidPosition(resourcePoint.position))
                {
                    Debug.LogError($"资源点位置无效: {resourcePoint.position}");
                    return false;
                }
            }
            
            // 检查建筑
            foreach (var building in buildings)
            {
                if (!IsValidPosition(building.position))
                {
                    Debug.LogError($"建筑位置无效: {building.position}");
                    return false;
                }
            }
            
            return true;
        }
    }
    
    /// <summary>
    /// 瓦片数据
    /// </summary>
    [System.Serializable]
    public class TileData
    {
        public Vector2Int position;
        public ObjectType objectType = ObjectType.None;
        public int terrainType = 0; // 0=草地, 1=岩石, 2=水域, 3=道路
        public bool isWalkable = true;
        public bool isBuildable = true;
    }
    
    /// <summary>
    /// 敌人波次数据
    /// </summary>
    [System.Serializable]
    public class EnemyWaveData
    {
        public int waveNumber = 1;
        public float spawnDelay = 1.0f;
        public List<EnemySpawnData> enemies = new List<EnemySpawnData>();
        public Vector2Int spawnPosition = new Vector2Int(0, 0);
        public Vector2Int targetPosition = new Vector2Int(19, 19);
    }
    
    /// <summary>
    /// 敌人生成数据
    /// </summary>
    [System.Serializable]
    public class EnemySpawnData
    {
        public string enemyType = "BasicEnemy";
        public int count = 1;
        public float spawnInterval = 0.5f;
        public int level = 1;
    }
    
    /// <summary>
    /// 资源点数据
    /// </summary>
    [System.Serializable]
    public class ResourcePointData
    {
        public Vector2Int position;
        public ResourceType resourceType = ResourceType.Gold;
        public int resourceAmount = 100;
        public float respawnTime = 60f;
        public bool isActive = true;
    }
    
    /// <summary>
    /// 建筑数据
    /// </summary>
    [System.Serializable]
    public class BuildingData
    {
        public Vector2Int position;
        public string buildingType = "BasicTower";
        public int level = 1;
        public bool isNeutral = false;
        public bool isCapturable = true;
    }
    
    /// <summary>
    /// AI行为数据
    /// </summary>
    [System.Serializable]
    public class AIBehaviorData
    {
        public AIStrategy strategy = AIStrategy.Balanced;
        public float aggressionLevel = 0.5f;
        public float defenseLevel = 0.5f;
        public float resourceFocus = 0.5f;
        public float techFocus = 0.5f;
    }
    
    /// <summary>
    /// 胜利条件枚举
    /// </summary>
    public enum VictoryCondition
    {
        DestroyBase,        // 摧毁敌方基地
        SurviveTime,        // 存活指定时间
        CaptureArea,        // 占领指定区域
        CollectResources    // 收集指定资源
    }
    
    /// <summary>
    /// 资源类型枚举
    /// </summary>
    public enum ResourceType
    {
        Gold,           // 金币
        TechPoints,     // 科技点
        Energy,         // 能量
        Materials       // 材料
    }
    
    /// <summary>
    /// AI策略枚举
    /// </summary>
    public enum AIStrategy
    {
        Aggressive,     // 激进
        Defensive,      // 防御
        Balanced,       // 平衡
        Economic        // 经济
    }
}
