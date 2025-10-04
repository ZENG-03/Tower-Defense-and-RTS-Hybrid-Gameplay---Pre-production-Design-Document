using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 基地升级系统
/// 管理基地的升级、功能解锁和全局效果
/// </summary>
public class BaseUpgradeSystem : MonoBehaviour
{
    [Header("基地升级配置")]
    public bool enableDebugMode = false;
    public bool enableBaseUpgrades = true;
    public float baseUpgradeDelay = 2f; // 基地升级延迟（秒）
    
    [Header("基地等级配置")]
    public int maxBaseLevel = 5;
    public BaseLevelConfig[] baseLevelConfigs;
    
    // 单例模式
    private static BaseUpgradeSystem _instance;
    public static BaseUpgradeSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<BaseUpgradeSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("BaseUpgradeSystem");
                    _instance = go.AddComponent<BaseUpgradeSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 基地数据
    private int currentBaseLevel = 1;
    private float baseUpgradeProgress = 0f;
    private bool isUpgrading = false;
    private float upgradeStartTime = 0f;
    private float upgradeDuration = 0f;
    
    // 基地统计
    private BaseStatistics baseStats = new BaseStatistics();
    
    // 事件系统
    public static System.Action<int> OnBaseLevelChanged;
    public static System.Action<int> OnBaseUpgradeStarted;
    public static System.Action<int> OnBaseUpgradeCompleted;
    public static System.Action<BaseUpgradeEffect> OnBaseUpgradeEffectApplied;
    
    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
        
        // 初始化基地等级配置
        InitializeBaseLevelConfigs();
    }
    
    void Update()
    {
        if (isUpgrading)
        {
            UpdateBaseUpgradeProgress();
        }
    }
    
    /// <summary>
    /// 初始化基地等级配置
    /// </summary>
    void InitializeBaseLevelConfigs()
    {
        if (baseLevelConfigs == null || baseLevelConfigs.Length == 0)
        {
            baseLevelConfigs = new BaseLevelConfig[maxBaseLevel];
            
            // 等级 1
            baseLevelConfigs[0] = new BaseLevelConfig
            {
                level = 1,
                name = "初级基地",
                description = "基础的军事基地",
                upgradeCost = 0,
                upgradeTime = 0f,
                effects = new List<BaseUpgradeEffect>
                {
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockBuilding, value = (int)BuildingType.Barracks },
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockBuilding, value = (int)BuildingType.PowerPlant },
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockTech, value = (int)TechType.BasicInfantry },
                    new BaseUpgradeEffect { type = BaseEffectType.ResourceCapacity, value = 1000f }
                }
            };
            
            // 等级 2
            baseLevelConfigs[1] = new BaseLevelConfig
            {
                level = 2,
                name = "中级基地",
                description = "功能完善的军事基地",
                upgradeCost = 500,
                upgradeTime = 120f,
                effects = new List<BaseUpgradeEffect>
                {
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockBuilding, value = (int)BuildingType.Factory },
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockBuilding, value = (int)BuildingType.CannonTower },
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockTech, value = (int)TechType.BasicVehicles },
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockTech, value = (int)TechType.DefenseTech },
                    new BaseUpgradeEffect { type = BaseEffectType.ResourceCapacity, value = 2000f },
                    new BaseUpgradeEffect { type = BaseEffectType.UnitProductionSpeed, value = 1.1f }
                }
            };
            
            // 等级 3
            baseLevelConfigs[2] = new BaseLevelConfig
            {
                level = 3,
                name = "高级基地",
                description = "高度发达的军事基地",
                upgradeCost = 1000,
                upgradeTime = 180f,
                effects = new List<BaseUpgradeEffect>
                {
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockBuilding, value = (int)BuildingType.Airfield },
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockBuilding, value = (int)BuildingType.AAGun },
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockTech, value = (int)TechType.BasicAircraft },
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockTech, value = (int)TechType.UpgradeTech },
                    new BaseUpgradeEffect { type = BaseEffectType.ResourceCapacity, value = 3000f },
                    new BaseUpgradeEffect { type = BaseEffectType.UnitProductionSpeed, value = 1.2f },
                    new BaseUpgradeEffect { type = BaseEffectType.BuildingUpgradeSpeed, value = 1.1f }
                }
            };
            
            // 等级 4
            baseLevelConfigs[3] = new BaseLevelConfig
            {
                level = 4,
                name = "精英基地",
                description = "顶级军事基地",
                upgradeCost = 2000,
                upgradeTime = 240f,
                effects = new List<BaseUpgradeEffect>
                {
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockTech, value = (int)TechType.AdvancedVehicles },
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockTech, value = (int)TechType.AdvancedAircraft },
                    new BaseUpgradeEffect { type = BaseEffectType.ResourceCapacity, value = 4000f },
                    new BaseUpgradeEffect { type = BaseEffectType.UnitProductionSpeed, value = 1.3f },
                    new BaseUpgradeEffect { type = BaseEffectType.BuildingUpgradeSpeed, value = 1.2f },
                    new BaseUpgradeEffect { type = BaseEffectType.ResearchSpeed, value = 1.2f }
                }
            };
            
            // 等级 5
            baseLevelConfigs[4] = new BaseLevelConfig
            {
                level = 5,
                name = "终极基地",
                description = "最强大的军事基地",
                upgradeCost = 4000,
                upgradeTime = 300f,
                effects = new List<BaseUpgradeEffect>
                {
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockTech, value = (int)TechType.EliteUnits },
                    new BaseUpgradeEffect { type = BaseEffectType.UnlockTech, value = (int)TechType.SuperWeapons },
                    new BaseUpgradeEffect { type = BaseEffectType.ResourceCapacity, value = 5000f },
                    new BaseUpgradeEffect { type = BaseEffectType.UnitProductionSpeed, value = 1.5f },
                    new BaseUpgradeEffect { type = BaseEffectType.BuildingUpgradeSpeed, value = 1.3f },
                    new BaseUpgradeEffect { type = BaseEffectType.ResearchSpeed, value = 1.5f },
                    new BaseUpgradeEffect { type = BaseEffectType.GlobalDamageBonus, value = 1.2f }
                }
            };
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"基地等级配置初始化完成，共 {baseLevelConfigs.Length} 个等级");
        }
    }
    
    /// <summary>
    /// 更新基地升级进度
    /// </summary>
    void UpdateBaseUpgradeProgress()
    {
        if (!isUpgrading) return;
        
        float elapsed = Time.time - upgradeStartTime;
        baseUpgradeProgress = Mathf.Clamp01(elapsed / upgradeDuration);
        
        // 检查是否升级完成
        if (baseUpgradeProgress >= 1f)
        {
            CompleteBaseUpgrade();
        }
    }
    
    /// <summary>
    /// 开始基地升级
    /// </summary>
    public bool StartBaseUpgrade()
    {
        if (!CanUpgradeBase())
        {
            if (enableDebugMode)
            {
                Debug.LogWarning("无法升级基地");
            }
            return false;
        }
        
        // 消耗资源
        if (!ConsumeUpgradeResources())
        {
            if (enableDebugMode)
            {
                Debug.LogWarning("资源不足，无法升级基地");
            }
            return false;
        }
        
        // 开始升级
        int nextLevel = currentBaseLevel + 1;
        var levelConfig = GetBaseLevelConfig(nextLevel);
        
        isUpgrading = true;
        upgradeStartTime = Time.time;
        upgradeDuration = levelConfig.upgradeTime;
        baseUpgradeProgress = 0f;
        
        if (enableDebugMode)
        {
            Debug.Log($"开始基地升级到等级 {nextLevel}");
        }
        
        OnBaseUpgradeStarted?.Invoke(nextLevel);
        
        return true;
    }
    
    /// <summary>
    /// 完成基地升级
    /// </summary>
    void CompleteBaseUpgrade()
    {
        if (!isUpgrading) return;
        
        int newLevel = currentBaseLevel + 1;
        var levelConfig = GetBaseLevelConfig(newLevel);
        
        // 应用升级效果
        ApplyBaseUpgradeEffects(levelConfig);
        
        // 更新基地等级
        currentBaseLevel = newLevel;
        isUpgrading = false;
        baseUpgradeProgress = 0f;
        
        if (enableDebugMode)
        {
            Debug.Log($"基地升级完成，当前等级: {currentBaseLevel}");
        }
        
        OnBaseUpgradeCompleted?.Invoke(currentBaseLevel);
        OnBaseLevelChanged?.Invoke(currentBaseLevel);
    }
    
    /// <summary>
    /// 检查是否可以升级基地
    /// </summary>
    bool CanUpgradeBase()
    {
        // 检查是否已达到最大等级
        if (currentBaseLevel >= maxBaseLevel)
        {
            return false;
        }
        
        // 检查是否正在升级
        if (isUpgrading)
        {
            return false;
        }
        
        // 检查前置条件
        if (!AreUpgradePrerequisitesMet())
        {
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// 检查升级前置条件
    /// </summary>
    bool AreUpgradePrerequisitesMet()
    {
        int nextLevel = currentBaseLevel + 1;
        var levelConfig = GetBaseLevelConfig(nextLevel);
        
        // 检查科技要求
        if (levelConfig.requiredTechs != null)
        {
            foreach (var techType in levelConfig.requiredTechs)
            {
                if (TechUnlockSystem.Instance != null && !TechUnlockSystem.Instance.IsTechUnlocked(techType))
                {
                    return false;
                }
            }
        }
        
        // 检查建筑要求
        if (levelConfig.requiredBuildings != null)
        {
            foreach (var buildingType in levelConfig.requiredBuildings)
            {
                if (!IsBuildingBuilt(buildingType))
                {
                    return false;
                }
            }
        }
        
        return true;
    }
    
    /// <summary>
    /// 消耗升级资源
    /// </summary>
    bool ConsumeUpgradeResources()
    {
        int nextLevel = currentBaseLevel + 1;
        var levelConfig = GetBaseLevelConfig(nextLevel);
        
        int requiredGold = levelConfig.upgradeCost;
        int requiredTechPoints = levelConfig.techPointCost;
        
        if (DualResourceSystem.Instance != null)
        {
            return DualResourceSystem.Instance.SpendResources(requiredGold, requiredTechPoints, $"基地升级到等级 {nextLevel}");
        }
        
        return false;
    }
    
    /// <summary>
    /// 应用基地升级效果
    /// </summary>
    void ApplyBaseUpgradeEffects(BaseLevelConfig levelConfig)
    {
        if (levelConfig.effects == null) return;
        
        foreach (var effect in levelConfig.effects)
        {
            ApplyBaseUpgradeEffect(effect);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"应用基地升级效果，等级: {levelConfig.level}");
        }
    }
    
    /// <summary>
    /// 应用单个基地升级效果
    /// </summary>
    void ApplyBaseUpgradeEffect(BaseUpgradeEffect effect)
    {
        switch (effect.type)
        {
            case BaseEffectType.UnlockBuilding:
                UnlockBuildingType((BuildingType)effect.value);
                break;
                
            case BaseEffectType.UnlockTech:
                UnlockTechType((TechType)effect.value);
                break;
                
            case BaseEffectType.ResourceCapacity:
                IncreaseResourceCapacity(effect.value);
                break;
                
            case BaseEffectType.UnitProductionSpeed:
                ApplyUnitProductionSpeedBonus(effect.value);
                break;
                
            case BaseEffectType.BuildingUpgradeSpeed:
                ApplyBuildingUpgradeSpeedBonus(effect.value);
                break;
                
            case BaseEffectType.ResearchSpeed:
                ApplyResearchSpeedBonus(effect.value);
                break;
                
            case BaseEffectType.GlobalDamageBonus:
                ApplyGlobalDamageBonus(effect.value);
                break;
                
            case BaseEffectType.GlobalDefenseBonus:
                ApplyGlobalDefenseBonus(effect.value);
                break;
                
            case BaseEffectType.GlobalRangeBonus:
                ApplyGlobalRangeBonus(effect.value);
                break;
        }
        
        OnBaseUpgradeEffectApplied?.Invoke(effect);
    }
    
    /// <summary>
    /// 解锁建筑类型
    /// </summary>
    void UnlockBuildingType(BuildingType buildingType)
    {
        // 通知建筑系统解锁新建筑
        if (BuildingManager.Instance != null)
        {
            // 这里需要根据实际的建筑管理系统实现
            // BuildingManager.Instance.UnlockBuildingType(buildingType);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"解锁建筑类型: {buildingType}");
        }
    }
    
    /// <summary>
    /// 解锁科技类型
    /// </summary>
    void UnlockTechType(TechType techType)
    {
        // 通知科技系统解锁新科技
        if (TechUnlockSystem.Instance != null)
        {
            TechUnlockSystem.Instance.ForceUnlockTech(techType);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"解锁科技类型: {techType}");
        }
    }
    
    /// <summary>
    /// 增加资源容量
    /// </summary>
    void IncreaseResourceCapacity(float capacity)
    {
        if (DualResourceSystem.Instance != null)
        {
            int newGoldCap = Mathf.RoundToInt(DualResourceSystem.Instance.maxGold * capacity);
            int newTechCap = Mathf.RoundToInt(DualResourceSystem.Instance.maxTechPoints * capacity);
            
            DualResourceSystem.Instance.SetResourceCap(newGoldCap, newTechCap);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"增加资源容量: {capacity}");
        }
    }
    
    /// <summary>
    /// 应用单位生产速度加成
    /// </summary>
    void ApplyUnitProductionSpeedBonus(float bonus)
    {
        if (UnitProductionSystem.Instance != null)
        {
            UnitProductionSystem.Instance.globalProductionSpeedMultiplier *= bonus;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"应用单位生产速度加成: {bonus}");
        }
    }
    
    /// <summary>
    /// 应用建筑升级速度加成
    /// </summary>
    void ApplyBuildingUpgradeSpeedBonus(float bonus)
    {
        if (BuildingUpgradeSystem.Instance != null)
        {
            BuildingUpgradeSystem.Instance.globalUpgradeSpeedMultiplier *= bonus;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"应用建筑升级速度加成: {bonus}");
        }
    }
    
    /// <summary>
    /// 应用研究速度加成
    /// </summary>
    void ApplyResearchSpeedBonus(float bonus)
    {
        if (TechUnlockSystem.Instance != null)
        {
            // 这里需要根据实际的科技系统实现
            // TechUnlockSystem.Instance.ApplyResearchSpeedBonus(bonus);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"应用研究速度加成: {bonus}");
        }
    }
    
    /// <summary>
    /// 应用全局伤害加成
    /// </summary>
    void ApplyGlobalDamageBonus(float bonus)
    {
        if (UnifiedAttackSystem.Instance != null)
        {
            UnifiedAttackSystem.Instance.globalDamageMultiplier *= bonus;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"应用全局伤害加成: {bonus}");
        }
    }
    
    /// <summary>
    /// 应用全局防御加成
    /// </summary>
    void ApplyGlobalDefenseBonus(float bonus)
    {
        // 这里需要根据实际的防御系统实现
        if (enableDebugMode)
        {
            Debug.Log($"应用全局防御加成: {bonus}");
        }
    }
    
    /// <summary>
    /// 应用全局射程加成
    /// </summary>
    void ApplyGlobalRangeBonus(float bonus)
    {
        // 这里需要根据实际的攻击系统实现
        if (enableDebugMode)
        {
            Debug.Log($"应用全局射程加成: {bonus}");
        }
    }
    
    /// <summary>
    /// 获取基地等级配置
    /// </summary>
    BaseLevelConfig GetBaseLevelConfig(int level)
    {
        if (level < 1 || level > baseLevelConfigs.Length)
        {
            return null;
        }
        
        return baseLevelConfigs[level - 1];
    }
    
    /// <summary>
    /// 检查建筑是否已建造
    /// </summary>
    bool IsBuildingBuilt(BuildingType buildingType)
    {
        // 这里需要根据实际的建筑管理系统实现
        // 临时返回true
        return true;
    }
    
    /// <summary>
    /// 获取当前基地等级
    /// </summary>
    public int GetCurrentBaseLevel()
    {
        return currentBaseLevel;
    }
    
    /// <summary>
    /// 获取基地升级进度
    /// </summary>
    public float GetBaseUpgradeProgress()
    {
        return baseUpgradeProgress;
    }
    
    /// <summary>
    /// 检查是否正在升级
    /// </summary>
    public bool IsUpgrading()
    {
        return isUpgrading;
    }
    
    /// <summary>
    /// 获取升级所需资源
    /// </summary>
    public (int gold, int techPoints) GetUpgradeCosts()
    {
        if (currentBaseLevel >= maxBaseLevel)
        {
            return (0, 0);
        }
        
        var levelConfig = GetBaseLevelConfig(currentBaseLevel + 1);
        if (levelConfig == null)
        {
            return (0, 0);
        }
        
        return (levelConfig.upgradeCost, levelConfig.techPointCost);
    }
    
    /// <summary>
    /// 获取升级所需时间
    /// </summary>
    public float GetUpgradeTime()
    {
        if (currentBaseLevel >= maxBaseLevel)
        {
            return 0f;
        }
        
        var levelConfig = GetBaseLevelConfig(currentBaseLevel + 1);
        if (levelConfig == null)
        {
            return 0f;
        }
        
        return levelConfig.upgradeTime;
    }
    
    /// <summary>
    /// 获取基地等级配置
    /// </summary>
    public BaseLevelConfig GetBaseLevelConfig(int level)
    {
        return GetBaseLevelConfig(level);
    }
    
    /// <summary>
    /// 获取基地统计
    /// </summary>
    public BaseStatistics GetBaseStatistics()
    {
        return baseStats;
    }
    
    /// <summary>
    /// 更新基地统计
    /// </summary>
    void UpdateBaseStatistics()
    {
        baseStats.currentLevel = currentBaseLevel;
        baseStats.isUpgrading = isUpgrading;
        baseStats.upgradeProgress = baseUpgradeProgress;
        baseStats.maxLevel = maxBaseLevel;
    }
    
    /// <summary>
    /// 重置基地系统
    /// </summary>
    public void ResetBaseSystem()
    {
        currentBaseLevel = 1;
        baseUpgradeProgress = 0f;
        isUpgrading = false;
        upgradeStartTime = 0f;
        upgradeDuration = 0f;
        
        if (enableDebugMode)
        {
            Debug.Log("基地系统重置");
        }
    }
    
    /// <summary>
    /// 强制升级基地
    /// </summary>
    public void ForceUpgradeBase(int targetLevel)
    {
        if (targetLevel < 1 || targetLevel > maxBaseLevel || targetLevel <= currentBaseLevel)
        {
            return;
        }
        
        // 直接升级到目标等级
        for (int level = currentBaseLevel + 1; level <= targetLevel; level++)
        {
            var levelConfig = GetBaseLevelConfig(level);
            if (levelConfig != null)
            {
                ApplyBaseUpgradeEffects(levelConfig);
                currentBaseLevel = level;
            }
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"强制升级基地到等级 {currentBaseLevel}");
        }
        
        OnBaseLevelChanged?.Invoke(currentBaseLevel);
    }
    
    /// <summary>
    /// 保存基地数据
    /// </summary>
    public BaseSaveData SaveBaseData()
    {
        return new BaseSaveData
        {
            currentLevel = currentBaseLevel,
            upgradeProgress = baseUpgradeProgress,
            isUpgrading = isUpgrading,
            upgradeStartTime = upgradeStartTime,
            upgradeDuration = upgradeDuration
        };
    }
    
    /// <summary>
    /// 加载基地数据
    /// </summary>
    public void LoadBaseData(BaseSaveData data)
    {
        if (data == null) return;
        
        currentBaseLevel = data.currentLevel;
        baseUpgradeProgress = data.upgradeProgress;
        isUpgrading = data.isUpgrading;
        upgradeStartTime = data.upgradeStartTime;
        upgradeDuration = data.upgradeDuration;
        
        if (enableDebugMode)
        {
            Debug.Log($"加载基地数据: 等级 {currentBaseLevel}, 升级中 {isUpgrading}");
        }
    }
}

/// <summary>
/// 基地效果类型
/// </summary>
public enum BaseEffectType
{
    UnlockBuilding,        // 解锁建筑
    UnlockTech,           // 解锁科技
    ResourceCapacity,     // 资源容量
    UnitProductionSpeed,  // 单位生产速度
    BuildingUpgradeSpeed, // 建筑升级速度
    ResearchSpeed,        // 研究速度
    GlobalDamageBonus,    // 全局伤害加成
    GlobalDefenseBonus,   // 全局防御加成
    GlobalRangeBonus      // 全局射程加成
}

/// <summary>
/// 基地等级配置
/// </summary>
[System.Serializable]
public class BaseLevelConfig
{
    public int level;
    public string name;
    public string description;
    public int upgradeCost;
    public int techPointCost;
    public float upgradeTime;
    public List<TechType> requiredTechs;
    public List<BuildingType> requiredBuildings;
    public List<BaseUpgradeEffect> effects;
}

/// <summary>
/// 基地升级效果
/// </summary>
[System.Serializable]
public class BaseUpgradeEffect
{
    public BaseEffectType type;
    public float value;
    public string description;
}

/// <summary>
/// 基地统计
/// </summary>
[System.Serializable]
public class BaseStatistics
{
    public int currentLevel;
    public bool isUpgrading;
    public float upgradeProgress;
    public int maxLevel;
}

/// <summary>
/// 基地保存数据
/// </summary>
[System.Serializable]
public class BaseSaveData
{
    public int currentLevel;
    public float upgradeProgress;
    public bool isUpgrading;
    public float upgradeStartTime;
    public float upgradeDuration;
}

