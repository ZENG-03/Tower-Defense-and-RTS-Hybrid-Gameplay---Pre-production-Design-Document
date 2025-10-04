using UnityEngine;

namespace Data
{
    /// <summary>
    /// 单位数据配置
    /// 定义所有单位的基础属性
    /// </summary>
    [CreateAssetMenu(fileName = "UnitData", menuName = "Game Data/Unit Data")]
    public class UnitData : ScriptableObject
    {
        [Header("基础信息")]
        public string unitName = "BasicUnit";
        public string unitDescription = "基础单位";
        public UnitType unitType = UnitType.Infantry;
        public Faction faction = Faction.Player;
        
        [Header("基础属性")]
        public int level = 1;
        public int maxHealth = 100;
        public int attack = 10;
        public int defense = 5;
        public float moveSpeed = 5f;
        public float attackSpeed = 1f;
        public float attackRange = 2f;
        public float visionRange = 5f;
        
        [Header("资源消耗")]
        public int goldCost = 100;
        public int techPointCost = 50;
        public float buildTime = 10f;
        
        [Header("AI设置")]
        public AIBehavior aiBehavior = AIBehavior.Aggressive;
        public float aggroRange = 3f;
        public float retreatHealthPercentage = 0.3f;
        
        [Header("视觉效果")]
        public Color unitColor = Color.white;
        public float unitScale = 1f;
        public Sprite unitSprite;
        public RuntimeAnimatorController animatorController;
        
        [Header("音效")]
        public AudioClip[] attackSounds;
        public AudioClip[] moveSounds;
        public AudioClip[] deathSounds;
        
        /// <summary>
        /// 初始化默认数据
        /// </summary>
        public void InitializeDefault()
        {
            unitName = "BasicUnit";
            unitDescription = "基础单位";
            unitType = UnitType.Infantry;
            faction = Faction.Player;
            
            level = 1;
            maxHealth = 100;
            attack = 10;
            defense = 5;
            moveSpeed = 5f;
            attackSpeed = 1f;
            attackRange = 2f;
            visionRange = 5f;
            
            goldCost = 100;
            techPointCost = 50;
            buildTime = 10f;
            
            aiBehavior = AIBehavior.Aggressive;
            aggroRange = 3f;
            retreatHealthPercentage = 0.3f;
            
            unitColor = Color.white;
            unitScale = 1f;
        }
        
        /// <summary>
        /// 获取升级后的属性
        /// </summary>
        public UnitData GetUpgradedData(int newLevel)
        {
            UnitData upgradedData = CreateInstance<UnitData>();
            
            // 复制基础数据
            upgradedData.unitName = unitName;
            upgradedData.unitDescription = unitDescription;
            upgradedData.unitType = unitType;
            upgradedData.faction = faction;
            
            // 计算升级后的属性
            float levelMultiplier = 1f + (newLevel - 1) * 0.2f;
            
            upgradedData.level = newLevel;
            upgradedData.maxHealth = Mathf.RoundToInt(maxHealth * levelMultiplier);
            upgradedData.attack = Mathf.RoundToInt(attack * levelMultiplier);
            upgradedData.defense = Mathf.RoundToInt(defense * levelMultiplier);
            upgradedData.moveSpeed = moveSpeed * (1f + (newLevel - 1) * 0.1f);
            upgradedData.attackSpeed = attackSpeed * (1f + (newLevel - 1) * 0.15f);
            upgradedData.attackRange = attackRange * (1f + (newLevel - 1) * 0.1f);
            upgradedData.visionRange = visionRange * (1f + (newLevel - 1) * 0.1f);
            
            // 升级成本
            upgradedData.goldCost = Mathf.RoundToInt(goldCost * levelMultiplier);
            upgradedData.techPointCost = Mathf.RoundToInt(techPointCost * levelMultiplier);
            upgradedData.buildTime = buildTime * (1f + (newLevel - 1) * 0.1f);
            
            // 保持其他属性不变
            upgradedData.aiBehavior = aiBehavior;
            upgradedData.aggroRange = aggroRange;
            upgradedData.retreatHealthPercentage = retreatHealthPercentage;
            upgradedData.unitColor = unitColor;
            upgradedData.unitScale = unitScale;
            upgradedData.unitSprite = unitSprite;
            upgradedData.animatorController = animatorController;
            upgradedData.attackSounds = attackSounds;
            upgradedData.moveSounds = moveSounds;
            upgradedData.deathSounds = deathSounds;
            
            return upgradedData;
        }
        
        /// <summary>
        /// 验证数据有效性
        /// </summary>
        public bool ValidateData()
        {
            if (string.IsNullOrEmpty(unitName))
            {
                Debug.LogError($"单位名称不能为空: {name}");
                return false;
            }
            
            if (maxHealth <= 0)
            {
                Debug.LogError($"单位生命值必须大于0: {unitName}");
                return false;
            }
            
            if (attack < 0)
            {
                Debug.LogError($"单位攻击力不能为负数: {unitName}");
                return false;
            }
            
            if (moveSpeed <= 0)
            {
                Debug.LogError($"单位移动速度必须大于0: {unitName}");
                return false;
            }
            
            if (attackSpeed <= 0)
            {
                Debug.LogError($"单位攻击速度必须大于0: {unitName}");
                return false;
            }
            
            if (goldCost < 0)
            {
                Debug.LogError($"单位金币消耗不能为负数: {unitName}");
                return false;
            }
            
            return true;
        }
    }
    
    /// <summary>
    /// 单位类型
    /// </summary>
    public enum UnitType
    {
        Infantry,   // 步兵
        Vehicle,    // 载具
        Aircraft,   // 飞行器
        Building    // 建筑
    }
    
    /// <summary>
    /// 阵营
    /// </summary>
    public enum Faction
    {
        Player,     // 玩家
        Enemy,      // 敌人
        Neutral     // 中立
    }
}
