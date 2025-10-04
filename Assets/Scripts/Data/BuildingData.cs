using UnityEngine;

namespace Data
{
    /// <summary>
    /// 建筑数据配置
    /// 定义所有建筑的基础属性
    /// </summary>
    [CreateAssetMenu(fileName = "BuildingData", menuName = "Game Data/Building Data")]
    public class BuildingData : ScriptableObject
    {
        [Header("基础信息")]
        public string buildingName = "BasicBuilding";
        public string buildingDescription = "基础建筑";
        public BuildingType buildingType = BuildingType.Defense;
        public Faction faction = Faction.Player;
        
        [Header("基础属性")]
        public int level = 1;
        public int maxHealth = 200;
        public int attack = 20;
        public int defense = 10;
        public float attackSpeed = 1f;
        public float attackRange = 4f;
        public float visionRange = 6f;
        
        [Header("资源消耗")]
        public int goldCost = 200;
        public int techPointCost = 100;
        public float buildTime = 15f;
        
        [Header("功能设置")]
        public bool canProduceUnits = false;
        public bool canGenerateResources = false;
        public bool canUpgrade = true;
        public bool isCapturable = false;
        
        [Header("生产设置")]
        public string[] producibleUnits;
        public float productionSpeed = 1f;
        public int maxProductionQueue = 5;
        
        [Header("资源生成")]
        public ResourceType resourceType = ResourceType.Gold;
        public int resourceAmount = 10;
        public float resourceInterval = 5f;
        
        [Header("视觉效果")]
        public Color buildingColor = Color.white;
        public Vector2 buildingSize = new Vector2(2, 2);
        public Sprite buildingSprite;
        public Sprite[] upgradeSprites;
        
        [Header("音效")]
        public AudioClip[] buildSounds;
        public AudioClip[] attackSounds;
        public AudioClip[] destructionSounds;
        
        /// <summary>
        /// 初始化默认数据
        /// </summary>
        public void InitializeDefault()
        {
            buildingName = "BasicBuilding";
            buildingDescription = "基础建筑";
            buildingType = BuildingType.Defense;
            faction = Faction.Player;
            
            level = 1;
            maxHealth = 200;
            attack = 20;
            defense = 10;
            attackSpeed = 1f;
            attackRange = 4f;
            visionRange = 6f;
            
            goldCost = 200;
            techPointCost = 100;
            buildTime = 15f;
            
            canProduceUnits = false;
            canGenerateResources = false;
            canUpgrade = true;
            isCapturable = false;
            
            productionSpeed = 1f;
            maxProductionQueue = 5;
            
            resourceType = ResourceType.Gold;
            resourceAmount = 10;
            resourceInterval = 5f;
            
            buildingColor = Color.white;
            buildingSize = new Vector2(2, 2);
        }
        
        /// <summary>
        /// 获取升级后的数据
        /// </summary>
        public BuildingData GetUpgradedData(int newLevel)
        {
            BuildingData upgradedData = CreateInstance<BuildingData>();
            
            // 复制基础数据
            upgradedData.buildingName = buildingName;
            upgradedData.buildingDescription = buildingDescription;
            upgradedData.buildingType = buildingType;
            upgradedData.faction = faction;
            
            // 计算升级后的属性
            float levelMultiplier = 1f + (newLevel - 1) * 0.3f;
            
            upgradedData.level = newLevel;
            upgradedData.maxHealth = Mathf.RoundToInt(maxHealth * levelMultiplier);
            upgradedData.attack = Mathf.RoundToInt(attack * levelMultiplier);
            upgradedData.defense = Mathf.RoundToInt(defense * levelMultiplier);
            upgradedData.attackSpeed = attackSpeed * (1f + (newLevel - 1) * 0.2f);
            upgradedData.attackRange = attackRange * (1f + (newLevel - 1) * 0.15f);
            upgradedData.visionRange = visionRange * (1f + (newLevel - 1) * 0.15f);
            
            // 升级成本
            upgradedData.goldCost = Mathf.RoundToInt(goldCost * levelMultiplier);
            upgradedData.techPointCost = Mathf.RoundToInt(techPointCost * levelMultiplier);
            upgradedData.buildTime = buildTime * (1f + (newLevel - 1) * 0.2f);
            
            // 保持功能设置不变
            upgradedData.canProduceUnits = canProduceUnits;
            upgradedData.canGenerateResources = canGenerateResources;
            upgradedData.canUpgrade = canUpgrade;
            upgradedData.isCapturable = isCapturable;
            
            // 升级生产设置
            upgradedData.producibleUnits = producibleUnits;
            upgradedData.productionSpeed = productionSpeed * (1f + (newLevel - 1) * 0.1f);
            upgradedData.maxProductionQueue = maxProductionQueue;
            
            // 升级资源生成
            upgradedData.resourceType = resourceType;
            upgradedData.resourceAmount = Mathf.RoundToInt(resourceAmount * levelMultiplier);
            upgradedData.resourceInterval = resourceInterval * (1f - (newLevel - 1) * 0.05f);
            
            // 保持视觉效果不变
            upgradedData.buildingColor = buildingColor;
            upgradedData.buildingSize = buildingSize;
            upgradedData.buildingSprite = buildingSprite;
            upgradedData.upgradeSprites = upgradeSprites;
            upgradedData.buildSounds = buildSounds;
            upgradedData.attackSounds = attackSounds;
            upgradedData.destructionSounds = destructionSounds;
            
            return upgradedData;
        }
        
        /// <summary>
        /// 验证数据有效性
        /// </summary>
        public bool ValidateData()
        {
            if (string.IsNullOrEmpty(buildingName))
            {
                Debug.LogError($"建筑名称不能为空: {name}");
                return false;
            }
            
            if (maxHealth <= 0)
            {
                Debug.LogError($"建筑生命值必须大于0: {buildingName}");
                return false;
            }
            
            if (goldCost < 0)
            {
                Debug.LogError($"建筑金币消耗不能为负数: {buildingName}");
                return false;
            }
            
            if (buildTime <= 0)
            {
                Debug.LogError($"建筑建造时间必须大于0: {buildingName}");
                return false;
            }
            
            return true;
        }
    }
    
    /// <summary>
    /// 建筑类型
    /// </summary>
    public enum BuildingType
    {
        Defense,    // 防御建筑
        Production, // 生产建筑
        Resource,   // 资源建筑
        Special     // 特殊建筑
    }
}
