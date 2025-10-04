using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 建筑升级系统
/// 管理所有建筑的升级逻辑，包括资源消耗、时间管理和效果应用
/// </summary>
public class BuildingUpgradeSystem : MonoBehaviour
{
    [Header("升级系统配置")]
    public bool enableDebugMode = false;
    public float globalUpgradeSpeedMultiplier = 1.0f;
    public bool enableUpgradeEffects = true;
    
    [Header("升级效果配置")]
    public GameObject upgradeEffectPrefab;
    public AudioClip upgradeCompleteSound;
    public AudioClip upgradeStartSound;
    
    // 单例模式
    private static BuildingUpgradeSystem _instance;
    public static BuildingUpgradeSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<BuildingUpgradeSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("BuildingUpgradeSystem");
                    _instance = go.AddComponent<BuildingUpgradeSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 升级数据缓存
    private Dictionary<Building, UpgradeData> upgradeDataCache = new Dictionary<Building, UpgradeData>();
    private Queue<UpgradeEvent> upgradeEventQueue = new Queue<UpgradeEvent>();
    
    // 事件系统
    public static System.Action<Building, int> OnUpgradeStarted;
    public static System.Action<Building, int> OnUpgradeCompleted;
    public static System.Action<Building> OnUpgradeCancelled;
    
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
    }
    
    void Update()
    {
        ProcessUpgradeQueue();
        UpdateUpgradeProgress();
    }
    
    /// <summary>
    /// 处理升级队列
    /// </summary>
    void ProcessUpgradeQueue()
    {
        while (upgradeEventQueue.Count > 0)
        {
            UpgradeEvent upgradeEvent = upgradeEventQueue.Dequeue();
            ExecuteUpgrade(upgradeEvent);
        }
    }
    
    /// <summary>
    /// 更新升级进度
    /// </summary>
    void UpdateUpgradeProgress()
    {
        var buildingsToRemove = new List<Building>();
        
        foreach (var kvp in upgradeDataCache)
        {
            Building building = kvp.Key;
            UpgradeData data = kvp.Value;
            
            if (building == null)
            {
                buildingsToRemove.Add(building);
                continue;
            }
            
            if (data.isUpgrading)
            {
                data.currentUpgradeTime += Time.deltaTime * globalUpgradeSpeedMultiplier;
                
                // 检查是否升级完成
                if (data.currentUpgradeTime >= data.totalUpgradeTime)
                {
                    CompleteUpgrade(building, data);
                }
            }
        }
        
        // 清理无效建筑
        foreach (var building in buildingsToRemove)
        {
            upgradeDataCache.Remove(building);
        }
    }
    
    /// <summary>
    /// 开始升级建筑
    /// </summary>
    public bool StartUpgrade(Building building, int targetLevel)
    {
        if (building == null) return false;
        
        // 检查升级条件
        if (!CanUpgrade(building, targetLevel))
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"无法升级建筑 {building.name} 到等级 {targetLevel}");
            }
            return false;
        }
        
        // 消耗资源
        if (!ConsumeUpgradeResources(building, targetLevel))
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"资源不足，无法升级建筑 {building.name}");
            }
            return false;
        }
        
        // 创建升级数据
        UpgradeData upgradeData = new UpgradeData
        {
            targetLevel = targetLevel,
            currentUpgradeTime = 0f,
            totalUpgradeTime = GetUpgradeTime(building, targetLevel),
            isUpgrading = true,
            startTime = Time.time
        };
        
        upgradeDataCache[building] = upgradeData;
        
        // 播放升级开始效果
        if (enableUpgradeEffects)
        {
            PlayUpgradeStartEffect(building);
        }
        
        OnUpgradeStarted?.Invoke(building, targetLevel);
        
        if (enableDebugMode)
        {
            Debug.Log($"开始升级建筑 {building.name} 到等级 {targetLevel}");
        }
        
        return true;
    }
    
    /// <summary>
    /// 取消升级
    /// </summary>
    public bool CancelUpgrade(Building building)
    {
        if (building == null) return false;
        
        if (!upgradeDataCache.ContainsKey(building)) return false;
        
        UpgradeData data = upgradeDataCache[building];
        if (!data.isUpgrading) return false;
        
        // 退还部分资源
        RefundUpgradeResources(building, data);
        
        // 停止升级
        data.isUpgrading = false;
        data.currentUpgradeTime = 0f;
        
        OnUpgradeCancelled?.Invoke(building);
        
        if (enableDebugMode)
        {
            Debug.Log($"取消升级建筑 {building.name}");
        }
        
        return true;
    }
    
    /// <summary>
    /// 检查是否可以升级
    /// </summary>
    bool CanUpgrade(Building building, int targetLevel)
    {
        if (building == null) return false;
        
        // 检查当前等级
        if (building.currentLevel >= targetLevel) return false;
        
        // 检查最大等级
        if (targetLevel > building.maxLevel) return false;
        
        // 检查是否正在升级
        if (upgradeDataCache.ContainsKey(building) && upgradeDataCache[building].isUpgrading)
        {
            return false;
        }
        
        // 检查前置条件
        if (!CheckUpgradePrerequisites(building, targetLevel))
        {
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// 检查升级前置条件
    /// </summary>
    bool CheckUpgradePrerequisites(Building building, int targetLevel)
    {
        // 检查科技点要求
        int requiredTechPoints = GetRequiredTechPoints(building, targetLevel);
        if (ResourceManager.Instance != null && ResourceManager.Instance.GetTechPoints() < requiredTechPoints)
        {
            return false;
        }
        
        // 检查其他建筑等级要求
        var prerequisites = GetUpgradePrerequisites(building, targetLevel);
        foreach (var prereq in prerequisites)
        {
            if (!CheckBuildingPrerequisite(prereq.buildingType, prereq.requiredLevel))
            {
                return false;
            }
        }
        
        return true;
    }
    
    /// <summary>
    /// 检查建筑前置条件
    /// </summary>
    bool CheckBuildingPrerequisite(BuildingType buildingType, int requiredLevel)
    {
        // 这里需要根据实际项目实现
        // 检查指定类型的建筑是否达到要求等级
        return true; // 临时返回true
    }
    
    /// <summary>
    /// 消耗升级资源
    /// </summary>
    bool ConsumeUpgradeResources(Building building, int targetLevel)
    {
        if (ResourceManager.Instance == null) return false;
        
        int requiredGold = GetRequiredGold(building, targetLevel);
        int requiredTechPoints = GetRequiredTechPoints(building, targetLevel);
        
        if (ResourceManager.Instance.GetGold() >= requiredGold && 
            ResourceManager.Instance.GetTechPoints() >= requiredTechPoints)
        {
            ResourceManager.Instance.SpendGold(requiredGold);
            ResourceManager.Instance.SpendTechPoints(requiredTechPoints);
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 退还升级资源
    /// </summary>
    void RefundUpgradeResources(Building building, UpgradeData data)
    {
        if (ResourceManager.Instance == null) return;
        
        // 退还部分资源（例如80%）
        float refundRatio = 0.8f;
        float progressRatio = data.currentUpgradeTime / data.totalUpgradeTime;
        
        int refundGold = Mathf.RoundToInt(GetRequiredGold(building, data.targetLevel) * refundRatio * (1f - progressRatio));
        int refundTechPoints = Mathf.RoundToInt(GetRequiredTechPoints(building, data.targetLevel) * refundRatio * (1f - progressRatio));
        
        ResourceManager.Instance.AddGold(refundGold);
        ResourceManager.Instance.AddTechPoints(refundTechPoints);
    }
    
    /// <summary>
    /// 完成升级
    /// </summary>
    void CompleteUpgrade(Building building, UpgradeData data)
    {
        if (building == null) return;
        
        // 应用升级效果
        ApplyUpgradeEffects(building, data.targetLevel);
        
        // 更新建筑等级
        building.currentLevel = data.targetLevel;
        
        // 停止升级
        data.isUpgrading = false;
        data.currentUpgradeTime = 0f;
        
        // 播放升级完成效果
        if (enableUpgradeEffects)
        {
            PlayUpgradeCompleteEffect(building);
        }
        
        OnUpgradeCompleted?.Invoke(building, data.targetLevel);
        
        if (enableDebugMode)
        {
            Debug.Log($"建筑 {building.name} 升级到等级 {data.targetLevel} 完成");
        }
    }
    
    /// <summary>
    /// 应用升级效果
    /// </summary>
    void ApplyUpgradeEffects(Building building, int newLevel)
    {
        if (building == null) return;
        
        // 更新建筑属性
        UpdateBuildingStats(building, newLevel);
        
        // 更新建筑外观
        UpdateBuildingAppearance(building, newLevel);
        
        // 更新建筑功能
        UpdateBuildingFunctions(building, newLevel);
    }
    
    /// <summary>
    /// 更新建筑属性
    /// </summary>
    void UpdateBuildingStats(Building building, int newLevel)
    {
        // 更新血量
        float healthMultiplier = GetHealthMultiplier(newLevel);
        building.maxHealth = Mathf.RoundToInt(building.baseHealth * healthMultiplier);
        building.currentHealth = building.maxHealth; // 升级时恢复满血
        
        // 更新攻击力（如果是防御建筑）
        if (building.buildingType == BuildingType.CannonTower || 
            building.buildingType == BuildingType.AAGun)
        {
            float attackMultiplier = GetAttackMultiplier(newLevel);
            building.attackPower = Mathf.RoundToInt(building.baseAttackPower * attackMultiplier);
        }
        
        // 更新攻击范围
        float rangeMultiplier = GetRangeMultiplier(newLevel);
        building.attackRange = building.baseAttackRange * rangeMultiplier;
        
        // 更新攻击速度
        float speedMultiplier = GetAttackSpeedMultiplier(newLevel);
        building.attackSpeed = building.baseAttackSpeed * speedMultiplier;
    }
    
    /// <summary>
    /// 更新建筑外观
    /// </summary>
    void UpdateBuildingAppearance(Building building, int newLevel)
    {
        // 更新建筑模型
        if (building.levelModels != null && newLevel <= building.levelModels.Length)
        {
            GameObject newModel = building.levelModels[newLevel - 1];
            if (newModel != null)
            {
                // 替换建筑模型
                // 这里需要根据实际项目实现模型替换逻辑
            }
        }
        
        // 更新建筑材质
        if (building.levelMaterials != null && newLevel <= building.levelMaterials.Length)
        {
            Material newMaterial = building.levelMaterials[newLevel - 1];
            if (newMaterial != null)
            {
                Renderer renderer = building.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material = newMaterial;
                }
            }
        }
    }
    
    /// <summary>
    /// 更新建筑功能
    /// </summary>
    void UpdateBuildingFunctions(Building building, int newLevel)
    {
        // 解锁新功能
        var newFunctions = GetUnlockedFunctions(building, newLevel);
        foreach (var function in newFunctions)
        {
            building.UnlockFunction(function);
        }
        
        // 更新生产速度（如果是生产建筑）
        if (building.isProductionBuilding)
        {
            float productionMultiplier = GetProductionSpeedMultiplier(newLevel);
            building.productionSpeedMultiplier = productionMultiplier;
        }
    }
    
    /// <summary>
    /// 获取升级所需金币
    /// </summary>
    int GetRequiredGold(Building building, int targetLevel)
    {
        if (building == null) return 0;
        
        // 基础升级成本
        int baseCost = building.baseUpgradeCost;
        
        // 等级成本递增
        float levelMultiplier = Mathf.Pow(1.5f, targetLevel - 1);
        
        return Mathf.RoundToInt(baseCost * levelMultiplier);
    }
    
    /// <summary>
    /// 获取升级所需科技点
    /// </summary>
    int GetRequiredTechPoints(Building building, int targetLevel)
    {
        if (building == null) return 0;
        
        // 基础科技点需求
        int baseTechPoints = building.baseTechPointsRequired;
        
        // 等级科技点递增
        float levelMultiplier = Mathf.Pow(1.3f, targetLevel - 1);
        
        return Mathf.RoundToInt(baseTechPoints * levelMultiplier);
    }
    
    /// <summary>
    /// 获取升级时间
    /// </summary>
    float GetUpgradeTime(Building building, int targetLevel)
    {
        if (building == null) return 0f;
        
        // 基础升级时间
        float baseTime = building.baseUpgradeTime;
        
        // 等级时间递增
        float levelMultiplier = Mathf.Pow(1.2f, targetLevel - 1);
        
        return baseTime * levelMultiplier;
    }
    
    /// <summary>
    /// 获取升级前置条件
    /// </summary>
    List<BuildingPrerequisite> GetUpgradePrerequisites(Building building, int targetLevel)
    {
        // 这里需要根据实际项目实现
        // 返回升级所需的前置条件
        return new List<BuildingPrerequisite>();
    }
    
    /// <summary>
    /// 获取血量倍数
    /// </summary>
    float GetHealthMultiplier(int level)
    {
        return 1f + (level - 1) * 0.3f; // 每级增加30%血量
    }
    
    /// <summary>
    /// 获取攻击力倍数
    /// </summary>
    float GetAttackMultiplier(int level)
    {
        return 1f + (level - 1) * 0.25f; // 每级增加25%攻击力
    }
    
    /// <summary>
    /// 获取攻击范围倍数
    /// </summary>
    float GetRangeMultiplier(int level)
    {
        return 1f + (level - 1) * 0.1f; // 每级增加10%攻击范围
    }
    
    /// <summary>
    /// 获取攻击速度倍数
    /// </summary>
    float GetAttackSpeedMultiplier(int level)
    {
        return 1f + (level - 1) * 0.15f; // 每级增加15%攻击速度
    }
    
    /// <summary>
    /// 获取生产速度倍数
    /// </summary>
    float GetProductionSpeedMultiplier(int level)
    {
        return 1f + (level - 1) * 0.2f; // 每级增加20%生产速度
    }
    
    /// <summary>
    /// 获取解锁的功能
    /// </summary>
    List<string> GetUnlockedFunctions(Building building, int newLevel)
    {
        List<string> functions = new List<string>();
        
        // 根据建筑类型和等级解锁不同功能
        switch (building.buildingType)
        {
            case BuildingType.Barracks:
                if (newLevel >= 2) functions.Add("AdvancedInfantry");
                if (newLevel >= 3) functions.Add("EliteInfantry");
                break;
                
            case BuildingType.Factory:
                if (newLevel >= 2) functions.Add("AdvancedVehicles");
                if (newLevel >= 3) functions.Add("EliteVehicles");
                break;
                
            case BuildingType.Airfield:
                if (newLevel >= 2) functions.Add("AdvancedAircraft");
                if (newLevel >= 3) functions.Add("EliteAircraft");
                break;
        }
        
        return functions;
    }
    
    /// <summary>
    /// 播放升级开始效果
    /// </summary>
    void PlayUpgradeStartEffect(Building building)
    {
        if (upgradeEffectPrefab != null)
        {
            GameObject effect = Instantiate(upgradeEffectPrefab, building.transform.position, Quaternion.identity);
            Destroy(effect, 5f);
        }
        
        if (upgradeStartSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(upgradeStartSound, building.transform.position);
        }
    }
    
    /// <summary>
    /// 播放升级完成效果
    /// </summary>
    void PlayUpgradeCompleteEffect(Building building)
    {
        if (upgradeCompleteSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(upgradeCompleteSound, building.transform.position);
        }
        
        // 播放升级完成特效
        if (upgradeEffectPrefab != null)
        {
            GameObject effect = Instantiate(upgradeEffectPrefab, building.transform.position, Quaternion.identity);
            Destroy(effect, 3f);
        }
    }
    
    /// <summary>
    /// 获取升级进度
    /// </summary>
    public float GetUpgradeProgress(Building building)
    {
        if (building == null) return 0f;
        
        if (!upgradeDataCache.ContainsKey(building)) return 0f;
        
        UpgradeData data = upgradeDataCache[building];
        if (!data.isUpgrading) return 0f;
        
        return data.currentUpgradeTime / data.totalUpgradeTime;
    }
    
    /// <summary>
    /// 检查是否正在升级
    /// </summary>
    public bool IsUpgrading(Building building)
    {
        if (building == null) return false;
        
        if (!upgradeDataCache.ContainsKey(building)) return false;
        
        return upgradeDataCache[building].isUpgrading;
    }
    
    /// <summary>
    /// 获取升级数据
    /// </summary>
    public UpgradeData GetUpgradeData(Building building)
    {
        if (building == null) return null;
        
        if (upgradeDataCache.ContainsKey(building))
        {
            return upgradeDataCache[building];
        }
        
        return null;
    }
    
    /// <summary>
    /// 注册建筑到升级系统
    /// </summary>
    public void RegisterBuilding(Building building)
    {
        if (building == null) return;
        
        if (!upgradeDataCache.ContainsKey(building))
        {
            upgradeDataCache[building] = new UpgradeData();
        }
    }
    
    /// <summary>
    /// 从升级系统注销建筑
    /// </summary>
    public void UnregisterBuilding(Building building)
    {
        if (building == null) return;
        
        upgradeDataCache.Remove(building);
    }
}

/// <summary>
/// 升级数据
/// </summary>
[System.Serializable]
public class UpgradeData
{
    public int targetLevel = 1;
    public float currentUpgradeTime = 0f;
    public float totalUpgradeTime = 0f;
    public bool isUpgrading = false;
    public float startTime = 0f;
}

/// <summary>
/// 升级事件
/// </summary>
[System.Serializable]
public class UpgradeEvent
{
    public Building building;
    public int targetLevel;
    public float upgradeTime;
}

/// <summary>
/// 建筑前置条件
/// </summary>
[System.Serializable]
public class BuildingPrerequisite
{
    public BuildingType buildingType;
    public int requiredLevel;
}
