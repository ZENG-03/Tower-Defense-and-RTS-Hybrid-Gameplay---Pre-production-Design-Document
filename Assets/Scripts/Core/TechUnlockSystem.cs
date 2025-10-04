using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 科技点解锁系统
/// 管理科技树、解锁条件和科技效果应用
/// </summary>
public class TechUnlockSystem : MonoBehaviour
{
    [Header("科技系统配置")]
    public bool enableDebugMode = false;
    public bool enableTechEffects = true;
    public float techUnlockDelay = 1f; // 科技解锁延迟（秒）
    
    [Header("科技树配置")]
    public TechTreeConfig techTreeConfig;
    public bool enableTechPrerequisites = true;
    public bool enableTechCosts = true;
    
    // 单例模式
    private static TechUnlockSystem _instance;
    public static TechUnlockSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<TechUnlockSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("TechUnlockSystem");
                    _instance = go.AddComponent<TechUnlockSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 科技数据
    private Dictionary<TechType, TechData> techDatabase = new Dictionary<TechType, TechData>();
    private List<TechUnlock> unlockedTechs = new List<TechUnlock>();
    private List<TechUnlock> pendingUnlocks = new List<TechUnlock>();
    
    // 科技统计
    private TechStatistics techStats = new TechStatistics();
    
    // 事件系统
    public static System.Action<TechType> OnTechUnlocked;
    public static System.Action<TechType> OnTechUnlockStarted;
    public static System.Action<TechType> OnTechUnlockCompleted;
    public static System.Action<TechType> OnTechEffectApplied;
    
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
        
        // 初始化科技数据库
        InitializeTechDatabase();
    }
    
    void Update()
    {
        // 处理待解锁的科技
        ProcessPendingUnlocks();
    }
    
    /// <summary>
    /// 初始化科技数据库
    /// </summary>
    void InitializeTechDatabase()
    {
        techDatabase.Clear();
        
        // 基础科技
        AddTechData(TechType.BasicInfantry, new TechData
        {
            name = "基础步兵",
            description = "解锁基础步兵单位",
            techCost = 0,
            unlockTime = 0f,
            prerequisites = new List<TechType>(),
            effects = new List<TechEffect>
            {
                new TechEffect { type = TechEffectType.UnlockUnit, value = (int)UnitType.Infantry }
            }
        });
        
        // 高级步兵
        AddTechData(TechType.AdvancedInfantry, new TechData
        {
            name = "高级步兵",
            description = "解锁高级步兵单位",
            techCost = 50,
            unlockTime = 30f,
            prerequisites = new List<TechType> { TechType.BasicInfantry },
            effects = new List<TechEffect>
            {
                new TechEffect { type = TechEffectType.UnlockUnit, value = (int)UnitType.Engineer },
                new TechEffect { type = TechEffectType.UnlockUnit, value = (int)UnitType.Specialist }
            }
        });
        
        // 基础载具
        AddTechData(TechType.BasicVehicles, new TechData
        {
            name = "基础载具",
            description = "解锁基础载具单位",
            techCost = 100,
            unlockTime = 45f,
            prerequisites = new List<TechType> { TechType.BasicInfantry },
            effects = new List<TechEffect>
            {
                new TechEffect { type = TechEffectType.UnlockUnit, value = (int)UnitType.Tank },
                new TechEffect { type = TechEffectType.UnlockBuilding, value = (int)BuildingType.Factory }
            }
        });
        
        // 高级载具
        AddTechData(TechType.AdvancedVehicles, new TechData
        {
            name = "高级载具",
            description = "解锁高级载具单位",
            techCost = 150,
            unlockTime = 60f,
            prerequisites = new List<TechType> { TechType.BasicVehicles },
            effects = new List<TechEffect>
            {
                new TechEffect { type = TechEffectType.UnlockUnit, value = (int)UnitType.HeavyTank },
                new TechEffect { type = TechEffectType.UnlockUnit, value = (int)UnitType.Artillery }
            }
        });
        
        // 基础空军
        AddTechData(TechType.BasicAircraft, new TechData
        {
            name = "基础空军",
            description = "解锁基础空军单位",
            techCost = 200,
            unlockTime = 75f,
            prerequisites = new List<TechType> { TechType.BasicVehicles },
            effects = new List<TechEffect>
            {
                new TechEffect { type = TechEffectType.UnlockUnit, value = (int)UnitType.Fighter },
                new TechEffect { type = TechEffectType.UnlockBuilding, value = (int)BuildingType.Airfield }
            }
        });
        
        // 高级空军
        AddTechData(TechType.AdvancedAircraft, new TechData
        {
            name = "高级空军",
            description = "解锁高级空军单位",
            techCost = 250,
            unlockTime = 90f,
            prerequisites = new List<TechType> { TechType.BasicAircraft },
            effects = new List<TechEffect>
            {
                new TechEffect { type = TechEffectType.UnlockUnit, value = (int)UnitType.Bomber },
                new TechEffect { type = TechEffectType.UnlockUnit, value = (int)UnitType.Transport }
            }
        });
        
        // 防御科技
        AddTechData(TechType.DefenseTech, new TechData
        {
            name = "防御科技",
            description = "解锁防御建筑和升级",
            techCost = 80,
            unlockTime = 40f,
            prerequisites = new List<TechType> { TechType.BasicInfantry },
            effects = new List<TechEffect>
            {
                new TechEffect { type = TechEffectType.UnlockBuilding, value = (int)BuildingType.CannonTower },
                new TechEffect { type = TechEffectType.UnlockBuilding, value = (int)BuildingType.AAGun }
            }
        });
        
        // 资源科技
        AddTechData(TechType.ResourceTech, new TechData
        {
            name = "资源科技",
            description = "提高资源产出效率",
            techCost = 60,
            unlockTime = 35f,
            prerequisites = new List<TechType> { TechType.BasicInfantry },
            effects = new List<TechEffect>
            {
                new TechEffect { type = TechEffectType.ResourceMultiplier, value = 1.2f },
                new TechEffect { type = TechEffectType.UnlockBuilding, value = (int)BuildingType.ResourceDepot }
            }
        });
        
        // 升级科技
        AddTechData(TechType.UpgradeTech, new TechData
        {
            name = "升级科技",
            description = "解锁建筑升级功能",
            techCost = 120,
            unlockTime = 50f,
            prerequisites = new List<TechType> { TechType.DefenseTech, TechType.ResourceTech },
            effects = new List<TechEffect>
            {
                new TechEffect { type = TechEffectType.UnlockUpgrade, value = 1 },
                new TechEffect { type = TechEffectType.UpgradeCostReduction, value = 0.9f }
            }
        });
        
        if (enableDebugMode)
        {
            Debug.Log($"科技数据库初始化完成，共 {techDatabase.Count} 项科技");
        }
    }
    
    /// <summary>
    /// 添加科技数据
    /// </summary>
    void AddTechData(TechType techType, TechData techData)
    {
        techDatabase[techType] = techData;
    }
    
    /// <summary>
    /// 处理待解锁的科技
    /// </summary>
    void ProcessPendingUnlocks()
    {
        var completedUnlocks = new List<TechUnlock>();
        
        foreach (var unlock in pendingUnlocks)
        {
            if (Time.time - unlock.startTime >= unlock.unlockTime)
            {
                CompleteTechUnlock(unlock);
                completedUnlocks.Add(unlock);
            }
        }
        
        // 移除已完成的解锁
        foreach (var unlock in completedUnlocks)
        {
            pendingUnlocks.Remove(unlock);
        }
    }
    
    /// <summary>
    /// 开始解锁科技
    /// </summary>
    public bool StartTechUnlock(TechType techType)
    {
        if (!CanUnlockTech(techType))
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"无法解锁科技: {techType}");
            }
            return false;
        }
        
        // 消耗科技点
        if (!ConsumeTechPoints(techType))
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"科技点不足，无法解锁: {techType}");
            }
            return false;
        }
        
        // 创建解锁记录
        TechUnlock unlock = new TechUnlock
        {
            techType = techType,
            startTime = Time.time,
            unlockTime = GetTechUnlockTime(techType)
        };
        
        pendingUnlocks.Add(unlock);
        
        if (enableDebugMode)
        {
            Debug.Log($"开始解锁科技: {techType}");
        }
        
        OnTechUnlockStarted?.Invoke(techType);
        
        return true;
    }
    
    /// <summary>
    /// 完成科技解锁
    /// </summary>
    void CompleteTechUnlock(TechUnlock unlock)
    {
        if (unlock == null) return;
        
        // 添加到已解锁列表
        unlockedTechs.Add(unlock);
        
        // 应用科技效果
        ApplyTechEffects(unlock.techType);
        
        // 更新统计
        UpdateTechStatistics();
        
        if (enableDebugMode)
        {
            Debug.Log($"完成科技解锁: {unlock.techType}");
        }
        
        OnTechUnlockCompleted?.Invoke(unlock.techType);
        OnTechUnlocked?.Invoke(unlock.techType);
    }
    
    /// <summary>
    /// 检查是否可以解锁科技
    /// </summary>
    bool CanUnlockTech(TechType techType)
    {
        if (!techDatabase.ContainsKey(techType)) return false;
        
        // 检查是否已经解锁
        if (IsTechUnlocked(techType)) return false;
        
        // 检查是否正在解锁
        if (IsTechUnlocking(techType)) return false;
        
        // 检查前置条件
        if (enableTechPrerequisites && !ArePrerequisitesMet(techType))
        {
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// 检查前置条件是否满足
    /// </summary>
    bool ArePrerequisitesMet(TechType techType)
    {
        if (!techDatabase.ContainsKey(techType)) return false;
        
        var prerequisites = techDatabase[techType].prerequisites;
        
        foreach (var prereq in prerequisites)
        {
            if (!IsTechUnlocked(prereq))
            {
                return false;
            }
        }
        
        return true;
    }
    
    /// <summary>
    /// 消耗科技点
    /// </summary>
    bool ConsumeTechPoints(TechType techType)
    {
        if (!techDatabase.ContainsKey(techType)) return false;
        
        int techCost = techDatabase[techType].techCost;
        
        if (techCost <= 0) return true; // 免费科技
        
        if (DualResourceSystem.Instance != null)
        {
            return DualResourceSystem.Instance.SpendTechPoints(techCost, $"解锁科技 {techType}");
        }
        
        return false;
    }
    
    /// <summary>
    /// 应用科技效果
    /// </summary>
    void ApplyTechEffects(TechType techType)
    {
        if (!techDatabase.ContainsKey(techType)) return;
        
        var effects = techDatabase[techType].effects;
        
        foreach (var effect in effects)
        {
            ApplyTechEffect(effect);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"应用科技效果: {techType}");
        }
        
        OnTechEffectApplied?.Invoke(techType);
    }
    
    /// <summary>
    /// 应用单个科技效果
    /// </summary>
    void ApplyTechEffect(TechEffect effect)
    {
        switch (effect.type)
        {
            case TechEffectType.UnlockUnit:
                UnlockUnitType((UnitType)effect.value);
                break;
                
            case TechEffectType.UnlockBuilding:
                UnlockBuildingType((BuildingType)effect.value);
                break;
                
            case TechEffectType.UnlockUpgrade:
                UnlockUpgradeSystem();
                break;
                
            case TechEffectType.ResourceMultiplier:
                ApplyResourceMultiplier(effect.value);
                break;
                
            case TechEffectType.UpgradeCostReduction:
                ApplyUpgradeCostReduction(effect.value);
                break;
                
            case TechEffectType.UnitStatBonus:
                ApplyUnitStatBonus(effect.value);
                break;
                
            case TechEffectType.BuildingStatBonus:
                ApplyBuildingStatBonus(effect.value);
                break;
        }
    }
    
    /// <summary>
    /// 解锁单位类型
    /// </summary>
    void UnlockUnitType(UnitType unitType)
    {
        // 通知单位生产系统解锁新单位
        if (UnitProductionSystem.Instance != null)
        {
            // 这里需要根据实际的单位生产系统实现
            // UnitProductionSystem.Instance.UnlockUnitType(unitType);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"解锁单位类型: {unitType}");
        }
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
    /// 解锁升级系统
    /// </summary>
    void UnlockUpgradeSystem()
    {
        // 通知建筑升级系统解锁升级功能
        if (BuildingUpgradeSystem.Instance != null)
        {
            // 这里需要根据实际的建筑升级系统实现
            // BuildingUpgradeSystem.Instance.EnableUpgradeSystem();
        }
        
        if (enableDebugMode)
        {
            Debug.Log("解锁升级系统");
        }
    }
    
    /// <summary>
    /// 应用资源倍数
    /// </summary>
    void ApplyResourceMultiplier(float multiplier)
    {
        if (DualResourceSystem.Instance != null)
        {
            DualResourceSystem.Instance.SetGlobalResourceMultiplier(multiplier);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"应用资源倍数: {multiplier}");
        }
    }
    
    /// <summary>
    /// 应用升级成本减少
    /// </summary>
    void ApplyUpgradeCostReduction(float reduction)
    {
        // 通知建筑升级系统应用成本减少
        if (BuildingUpgradeSystem.Instance != null)
        {
            // 这里需要根据实际的建筑升级系统实现
            // BuildingUpgradeSystem.Instance.ApplyCostReduction(reduction);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"应用升级成本减少: {reduction}");
        }
    }
    
    /// <summary>
    /// 应用单位属性加成
    /// </summary>
    void ApplyUnitStatBonus(float bonus)
    {
        // 通知单位系统应用属性加成
        if (UnifiedAttackSystem.Instance != null)
        {
            UnifiedAttackSystem.Instance.globalDamageMultiplier *= bonus;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"应用单位属性加成: {bonus}");
        }
    }
    
    /// <summary>
    /// 应用建筑属性加成
    /// </summary>
    void ApplyBuildingStatBonus(float bonus)
    {
        // 通知建筑系统应用属性加成
        if (enableDebugMode)
        {
            Debug.Log($"应用建筑属性加成: {bonus}");
        }
    }
    
    /// <summary>
    /// 获取科技解锁时间
    /// </summary>
    float GetTechUnlockTime(TechType techType)
    {
        if (!techDatabase.ContainsKey(techType)) return 0f;
        
        return techDatabase[techType].unlockTime;
    }
    
    /// <summary>
    /// 检查科技是否已解锁
    /// </summary>
    public bool IsTechUnlocked(TechType techType)
    {
        return unlockedTechs.Any(u => u.techType == techType);
    }
    
    /// <summary>
    /// 检查科技是否正在解锁
    /// </summary>
    public bool IsTechUnlocking(TechType techType)
    {
        return pendingUnlocks.Any(u => u.techType == techType);
    }
    
    /// <summary>
    /// 获取科技数据
    /// </summary>
    public TechData GetTechData(TechType techType)
    {
        if (techDatabase.ContainsKey(techType))
        {
            return techDatabase[techType];
        }
        
        return null;
    }
    
    /// <summary>
    /// 获取已解锁的科技列表
    /// </summary>
    public List<TechType> GetUnlockedTechs()
    {
        return unlockedTechs.Select(u => u.techType).ToList();
    }
    
    /// <summary>
    /// 获取可解锁的科技列表
    /// </summary>
    public List<TechType> GetAvailableTechs()
    {
        List<TechType> availableTechs = new List<TechType>();
        
        foreach (var kvp in techDatabase)
        {
            if (CanUnlockTech(kvp.Key))
            {
                availableTechs.Add(kvp.Key);
            }
        }
        
        return availableTechs;
    }
    
    /// <summary>
    /// 获取科技解锁进度
    /// </summary>
    public float GetTechUnlockProgress(TechType techType)
    {
        var unlock = pendingUnlocks.FirstOrDefault(u => u.techType == techType);
        if (unlock == null) return 0f;
        
        float elapsed = Time.time - unlock.startTime;
        return Mathf.Clamp01(elapsed / unlock.unlockTime);
    }
    
    /// <summary>
    /// 获取科技统计
    /// </summary>
    public TechStatistics GetTechStatistics()
    {
        return techStats;
    }
    
    /// <summary>
    /// 更新科技统计
    /// </summary>
    void UpdateTechStatistics()
    {
        techStats.totalTechs = techDatabase.Count;
        techStats.unlockedTechs = unlockedTechs.Count;
        techStats.pendingUnlocks = pendingUnlocks.Count;
        techStats.totalTechPointsSpent = unlockedTechs.Sum(u => GetTechData(u.techType)?.techCost ?? 0);
    }
    
    /// <summary>
    /// 重置科技系统
    /// </summary>
    public void ResetTechSystem()
    {
        unlockedTechs.Clear();
        pendingUnlocks.Clear();
        
        if (enableDebugMode)
        {
            Debug.Log("科技系统重置");
        }
    }
    
    /// <summary>
    /// 强制解锁科技
    /// </summary>
    public void ForceUnlockTech(TechType techType)
    {
        if (techDatabase.ContainsKey(techType) && !IsTechUnlocked(techType))
        {
            TechUnlock unlock = new TechUnlock
            {
                techType = techType,
                startTime = Time.time,
                unlockTime = 0f
            };
            
            unlockedTechs.Add(unlock);
            ApplyTechEffects(techType);
            UpdateTechStatistics();
            
            if (enableDebugMode)
            {
                Debug.Log($"强制解锁科技: {techType}");
            }
            
            OnTechUnlocked?.Invoke(techType);
        }
    }
    
    /// <summary>
    /// 取消科技解锁
    /// </summary>
    public bool CancelTechUnlock(TechType techType)
    {
        var unlock = pendingUnlocks.FirstOrDefault(u => u.techType == techType);
        if (unlock == null) return false;
        
        // 退还部分科技点
        RefundTechPoints(techType, unlock);
        
        pendingUnlocks.Remove(unlock);
        
        if (enableDebugMode)
        {
            Debug.Log($"取消科技解锁: {techType}");
        }
        
        return true;
    }
    
    /// <summary>
    /// 退还科技点
    /// </summary>
    void RefundTechPoints(TechType techType, TechUnlock unlock)
    {
        if (DualResourceSystem.Instance == null) return;
        
        var techData = GetTechData(techType);
        if (techData == null) return;
        
        // 退还部分科技点
        float refundRatio = 0.8f;
        float progressRatio = (Time.time - unlock.startTime) / unlock.unlockTime;
        
        int refundAmount = Mathf.RoundToInt(techData.techCost * refundRatio * (1f - progressRatio));
        
        DualResourceSystem.Instance.AddTechPoints(refundAmount, $"取消科技解锁 {techType}");
    }
    
    /// <summary>
    /// 保存科技数据
    /// </summary>
    public TechSaveData SaveTechData()
    {
        return new TechSaveData
        {
            unlockedTechs = unlockedTechs.Select(u => u.techType).ToArray(),
            pendingUnlocks = pendingUnlocks.ToArray()
        };
    }
    
    /// <summary>
    /// 加载科技数据
    /// </summary>
    public void LoadTechData(TechSaveData data)
    {
        if (data == null) return;
        
        unlockedTechs.Clear();
        pendingUnlocks.Clear();
        
        // 加载已解锁的科技
        if (data.unlockedTechs != null)
        {
            foreach (var techType in data.unlockedTechs)
            {
                TechUnlock unlock = new TechUnlock
                {
                    techType = techType,
                    startTime = Time.time,
                    unlockTime = 0f
                };
                
                unlockedTechs.Add(unlock);
                ApplyTechEffects(techType);
            }
        }
        
        // 加载待解锁的科技
        if (data.pendingUnlocks != null)
        {
            pendingUnlocks.AddRange(data.pendingUnlocks);
        }
        
        UpdateTechStatistics();
        
        if (enableDebugMode)
        {
            Debug.Log($"加载科技数据: {unlockedTechs.Count} 已解锁, {pendingUnlocks.Count} 待解锁");
        }
    }
}

/// <summary>
/// 科技类型
/// </summary>
public enum TechType
{
    BasicInfantry,      // 基础步兵
    AdvancedInfantry,   // 高级步兵
    BasicVehicles,      // 基础载具
    AdvancedVehicles,   // 高级载具
    BasicAircraft,      // 基础空军
    AdvancedAircraft,   // 高级空军
    DefenseTech,        // 防御科技
    ResourceTech,       // 资源科技
    UpgradeTech,        // 升级科技
    AdvancedDefense,    // 高级防御
    AdvancedResource,   // 高级资源
    EliteUnits,         // 精英单位
    SuperWeapons,       // 超级武器
    UltimateTech        // 终极科技
}

/// <summary>
/// 科技效果类型
/// </summary>
public enum TechEffectType
{
    UnlockUnit,           // 解锁单位
    UnlockBuilding,       // 解锁建筑
    UnlockUpgrade,        // 解锁升级
    ResourceMultiplier,   // 资源倍数
    UpgradeCostReduction, // 升级成本减少
    UnitStatBonus,        // 单位属性加成
    BuildingStatBonus,    // 建筑属性加成
    AttackSpeedBonus,     // 攻击速度加成
    DefenseBonus,         // 防御加成
    RangeBonus            // 射程加成
}

/// <summary>
/// 科技数据
/// </summary>
[System.Serializable]
public class TechData
{
    public string name;
    public string description;
    public int techCost;
    public float unlockTime;
    public List<TechType> prerequisites;
    public List<TechEffect> effects;
}

/// <summary>
/// 科技效果
/// </summary>
[System.Serializable]
public class TechEffect
{
    public TechEffectType type;
    public float value;
    public string description;
}

/// <summary>
/// 科技解锁记录
/// </summary>
[System.Serializable]
public class TechUnlock
{
    public TechType techType;
    public float startTime;
    public float unlockTime;
}

/// <summary>
/// 科技统计
/// </summary>
[System.Serializable]
public class TechStatistics
{
    public int totalTechs;
    public int unlockedTechs;
    public int pendingUnlocks;
    public int totalTechPointsSpent;
}

/// <summary>
/// 科技保存数据
/// </summary>
[System.Serializable]
public class TechSaveData
{
    public TechType[] unlockedTechs;
    public TechUnlock[] pendingUnlocks;
}

/// <summary>
/// 科技树配置
/// </summary>
[System.Serializable]
public class TechTreeConfig
{
    public bool enableTechTree = true;
    public bool enableTechPrerequisites = true;
    public bool enableTechCosts = true;
    public float globalUnlockTimeMultiplier = 1f;
    public float globalTechCostMultiplier = 1f;
}

