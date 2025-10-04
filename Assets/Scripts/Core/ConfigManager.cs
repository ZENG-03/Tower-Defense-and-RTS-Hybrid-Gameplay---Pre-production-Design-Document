using UnityEngine;
using System.Collections.Generic;
using System.IO;

namespace TD_RTS.Core
{
    /// <summary>
    /// 配置管理器
    /// 负责加载和管理游戏配置
    /// </summary>
    public class ConfigManager : MonoBehaviour
    {
        [Header("配置文件路径")]
        public string configPath = "Configs/";
        
        // 配置数据
        private Dictionary<string, object> configs = new Dictionary<string, object>();
        
        // 单例
        public static ConfigManager Instance { get; private set; }
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                LoadAllConfigs();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        /// <summary>
        /// 加载所有配置
        /// </summary>
        void LoadAllConfigs()
        {
            LoadGameConfig();
            LoadUnitConfig();
            LoadBuildingConfig();
            LoadDifficultyConfig();
        }
        
        /// <summary>
        /// 加载游戏配置
        /// </summary>
        void LoadGameConfig()
        {
            var config = new GameConfig
            {
                maxGameTime = 300f,
                victoryConditions = new List<string> { "DestroyEnemyBase", "ControlTerritory", "ResourceAdvantage" },
                mapSize = new Vector2Int(20, 20),
                startingResources = new ResourceConfig
                {
                    playerGold = 1000,
                    playerTechPoints = 0,
                    aiGold = 1000,
                    aiTechPoints = 0
                }
            };
            
            configs["GameConfig"] = config;
        }
        
        /// <summary>
        /// 加载单位配置
        /// </summary>
        void LoadUnitConfig()
        {
            var config = new UnitConfigData
            {
                units = new List<UnitConfig>
                {
                    new UnitConfig
                    {
                        unitType = Unit.UnitType.Scout,
                        unitClass = Unit.UnitClass.Infantry,
                        cost = 40,
                        maxHealth = 80,
                        attackDamage = 12,
                        moveSpeed = 3.5f,
                        productionTime = 25f,
                        visionRange = 12f,
                        canCapture = true,
                        role = "侦察/占领",
                        dpsScore = 2.5f,
                        durabilityScore = 2f
                    },
                    new UnitConfig
                    {
                        unitType = Unit.UnitType.LightTank,
                        unitClass = Unit.UnitClass.Armored,
                        cost = 120,
                        maxHealth = 220,
                        attackDamage = 45,
                        moveSpeed = 2.6f,
                        productionTime = 55f,
                        visionRange = 8f,
                        canCapture = false,
                        role = "主力机动",
                        dpsScore = 6f,
                        durabilityScore = 5f
                    },
                    new UnitConfig
                    {
                        unitType = Unit.UnitType.Tank,
                        unitClass = Unit.UnitClass.Armored,
                        cost = 180,
                        maxHealth = 320,
                        attackDamage = 70,
                        moveSpeed = 2.2f,
                        productionTime = 75f,
                        visionRange = 7f,
                        canCapture = false,
                        role = "突破重装",
                        dpsScore = 8f,
                        durabilityScore = 7f
                    },
                    new UnitConfig
                    {
                        unitType = Unit.UnitType.Engineer,
                        unitClass = Unit.UnitClass.Support,
                        cost = 100,
                        maxHealth = 80,
                        attackDamage = 10,
                        moveSpeed = 3f,
                        productionTime = 45f,
                        visionRange = 9f,
                        canCapture = true,
                        role = "维修/占领",
                        dpsScore = 1.5f,
                        durabilityScore = 2.5f
                    }
                }
            };
            configs["UnitConfig"] = config;
        }
        
        /// <summary>
        /// 加载建筑配置
        /// </summary>
        void LoadBuildingConfig()
        {
            var config = new BuildingConfigData
            {
                buildings = new List<BuildingConfig>
                {
                    new BuildingConfig
                    {
                        buildingType = Building.BuildingType.Barracks,
                        cost = 200,
                        maxHealth = 500,
                        productionSpeed = 1f,
                        canProduce = true,
                        productionTypes = new List<Unit.UnitType> { Unit.UnitType.Scout, Unit.UnitType.Engineer }
                    },
                    new BuildingConfig
                    {
                        buildingType = Building.BuildingType.Factory,
                        cost = 400,
                        maxHealth = 600,
                        productionSpeed = 1f,
                        canProduce = true,
                        // 工厂既可生产轻型坦克(主力) 也保留 Tank 兼容
                        productionTypes = new List<Unit.UnitType> { Unit.UnitType.LightTank, Unit.UnitType.Tank }
                    },
                    new BuildingConfig
                    {
                        buildingType = Building.BuildingType.CannonTower,
                        cost = 150,
                        maxHealth = 300,
                        attackDamage = 40,
                        attackRange = 4f,
                        canProduce = false
                    }
                }
            };
            configs["BuildingConfig"] = config;
        }
        
        /// <summary>
        /// 加载难度配置
        /// </summary>
        void LoadDifficultyConfig()
        {
            var config = new DifficultyConfigData
            {
                difficulties = new List<DifficultyConfig>
                {
                    new DifficultyConfig
                    {
                        name = "Easy",
                        aiResourceMultiplier = 1.0f,
                        aiProductionMultiplier = 1.0f,
                        aiDecisionSpeed = 3f,
                        assaultThreatThreshold = 0.8f,
                        assaultCooldownRange = new Vector2(90f, 120f)
                    },
                    new DifficultyConfig
                    {
                        name = "Normal",
                        aiResourceMultiplier = 1.2f,
                        aiProductionMultiplier = 1.3f,
                        aiDecisionSpeed = 2.5f,
                        assaultThreatThreshold = 0.6f,
                        assaultCooldownRange = new Vector2(80f, 110f)
                    },
                    new DifficultyConfig
                    {
                        name = "Hard",
                        aiResourceMultiplier = 1.5f,
                        aiProductionMultiplier = 1.6f,
                        aiDecisionSpeed = 2f,
                        assaultThreatThreshold = 0.4f,
                        assaultCooldownRange = new Vector2(70f, 100f)
                    }
                }
            };
            
            configs["DifficultyConfig"] = config;
        }
        
        /// <summary>
        /// 获取配置
        /// </summary>
        public T GetConfig<T>(string configName) where T : class
        {
            if (configs.ContainsKey(configName))
            {
                return configs[configName] as T;
            }
            return null;
        }
        
        /// <summary>
        /// 获取单位配置
        /// </summary>
        public UnitConfig GetUnitConfig(Unit.UnitType unitType)
        {
            var config = GetConfig<UnitConfigData>("UnitConfig");
            if (config != null)
            {
                foreach (var unit in config.units)
                {
                    if (unit.unitType == unitType)
                    {
                        return unit;
                    }
                }
            }
            return null;
        }
        
        /// <summary>
        /// 获取建筑配置
        /// </summary>
        public BuildingConfig GetBuildingConfig(Building.BuildingType buildingType)
        {
            var config = GetConfig<BuildingConfigData>("BuildingConfig");
            if (config != null)
            {
                foreach (var building in config.buildings)
                {
                    if (building.buildingType == buildingType)
                    {
                        return building;
                    }
                }
            }
            return null;
        }
        
        /// <summary>
        /// 获取难度配置
        /// </summary>
        public DifficultyConfig GetDifficultyConfig(string difficultyName)
        {
            var config = GetConfig<DifficultyConfigData>("DifficultyConfig");
            if (config != null)
            {
                foreach (var difficulty in config.difficulties)
                {
                    if (difficulty.name == difficultyName)
                    {
                        return difficulty;
                    }
                }
            }
            return null;
        }
    }
    
    // 配置数据结构
    [System.Serializable]
    public class GameConfig
    {
        public float maxGameTime;
        public List<string> victoryConditions;
        public Vector2Int mapSize;
        public ResourceConfig startingResources;
    }
    
    [System.Serializable]
    public class ResourceConfig
    {
        public int playerGold;
        public int playerTechPoints;
        public int aiGold;
        public int aiTechPoints;
    }
    
    [System.Serializable]
    public class UnitConfigData
    {
        public List<UnitConfig> units;
    }
    
    [System.Serializable]
    public class UnitConfig
    {
        public Unit.UnitType unitType;
        public Unit.UnitClass unitClass;
        public int cost;
        public int maxHealth;
        public int attackDamage;
        public float moveSpeed;
        public float productionTime;
        // 新增数据驱动属性
        public float visionRange = 0f;      // 0 表示使用默认
        public bool canCapture = false;     // 占领权限
        public string role;                 // UI 展示角色定位
        public float dpsScore;              // 相对DPS评分 (0-10)
        public float durabilityScore;       // 相对耐久评分 (0-10)
    }
    
    [System.Serializable]
    public class BuildingConfigData
    {
        public List<BuildingConfig> buildings;
    }
    
    [System.Serializable]
    public class BuildingConfig
    {
        public Building.BuildingType buildingType;
        public int cost;
        public int maxHealth;
        public float productionSpeed;
        public bool canProduce;
        public List<Unit.UnitType> productionTypes;
        public int attackDamage;
        public float attackRange;
    }
    
    [System.Serializable]
    public class DifficultyConfigData
    {
        public List<DifficultyConfig> difficulties;
    }
    
    [System.Serializable]
    public class DifficultyConfig
    {
        public string name;
        public float aiResourceMultiplier;
        public float aiProductionMultiplier;
        public float aiDecisionSpeed;
        public float assaultThreatThreshold;
        public Vector2 assaultCooldownRange;
    }
}
