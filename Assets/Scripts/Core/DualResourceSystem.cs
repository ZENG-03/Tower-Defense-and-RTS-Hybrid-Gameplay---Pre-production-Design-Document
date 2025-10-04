using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 双资源系统
/// 管理金币和科技点两种资源，包括产出、消耗、存储和事件通知
/// </summary>
public class DualResourceSystem : MonoBehaviour
{
    [Header("资源系统配置")]
    public bool enableDebugMode = false;
    public bool enableResourceEvents = true;
    public float globalResourceMultiplier = 1.0f;
    
    [Header("资源上限配置")]
    public int maxGold = 10000;
    public int maxTechPoints = 1000;
    public bool enableResourceCap = true;
    
    [Header("资源产出配置")]
    public float baseGoldIncome = 100f; // 每分钟基础金币产出
    public float baseTechPointIncome = 20f; // 每分钟基础科技点产出
    public float incomeUpdateInterval = 1f; // 收入更新间隔（秒）
    
    // 单例模式
    private static DualResourceSystem _instance;
    public static DualResourceSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<DualResourceSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("DualResourceSystem");
                    _instance = go.AddComponent<DualResourceSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 资源数据
    private int currentGold = 500;
    private int currentTechPoints = 50;
    private float lastIncomeUpdate = 0f;
    
    // 资源产出源
    private List<ResourceIncomeSource> goldIncomeSources = new List<ResourceIncomeSource>();
    private List<ResourceIncomeSource> techPointIncomeSources = new List<ResourceIncomeSource>();
    
    // 事件系统
    public static System.Action<int, int> OnGoldChanged; // 当前值, 变化量
    public static System.Action<int, int> OnTechPointsChanged; // 当前值, 变化量
    public static System.Action<ResourceType, int> OnResourceSpent; // 资源类型, 消耗量
    public static System.Action<ResourceType, int> OnResourceGained; // 资源类型, 获得量
    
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
        
        // 初始化基础收入
        AddGoldIncomeSource("Base", baseGoldIncome);
        AddTechPointIncomeSource("Base", baseTechPointIncome);
    }
    
    void Update()
    {
        UpdateResourceIncome();
    }
    
    /// <summary>
    /// 更新资源收入
    /// </summary>
    void UpdateResourceIncome()
    {
        if (Time.time - lastIncomeUpdate >= incomeUpdateInterval)
        {
            lastIncomeUpdate = Time.time;
            
            // 计算金币收入
            float goldIncome = CalculateTotalIncome(goldIncomeSources);
            if (goldIncome > 0)
            {
                AddGold(Mathf.RoundToInt(goldIncome * incomeUpdateInterval / 60f)); // 转换为每秒收入
            }
            
            // 计算科技点收入
            float techPointIncome = CalculateTotalIncome(techPointIncomeSources);
            if (techPointIncome > 0)
            {
                AddTechPoints(Mathf.RoundToInt(techPointIncome * incomeUpdateInterval / 60f)); // 转换为每秒收入
            }
        }
    }
    
    /// <summary>
    /// 计算总收入
    /// </summary>
    float CalculateTotalIncome(List<ResourceIncomeSource> sources)
    {
        float totalIncome = 0f;
        
        foreach (var source in sources)
        {
            if (source.isActive)
            {
                totalIncome += source.incomePerMinute * source.multiplier;
            }
        }
        
        return totalIncome * globalResourceMultiplier;
    }
    
    /// <summary>
    /// 获取当前金币
    /// </summary>
    public int GetGold()
    {
        return currentGold;
    }
    
    /// <summary>
    /// 获取当前科技点
    /// </summary>
    public int GetTechPoints()
    {
        return currentTechPoints;
    }
    
    /// <summary>
    /// 添加金币
    /// </summary>
    public void AddGold(int amount, string source = "Unknown")
    {
        if (amount <= 0) return;
        
        int oldGold = currentGold;
        currentGold += amount;
        
        // 应用资源上限
        if (enableResourceCap)
        {
            currentGold = Mathf.Min(currentGold, maxGold);
        }
        
        int actualGained = currentGold - oldGold;
        
        if (enableResourceEvents)
        {
            OnGoldChanged?.Invoke(currentGold, actualGained);
            OnResourceGained?.Invoke(ResourceType.Gold, actualGained);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"获得金币: +{actualGained} (来源: {source}), 当前: {currentGold}");
        }
    }
    
    /// <summary>
    /// 消耗金币
    /// </summary>
    public bool SpendGold(int amount, string purpose = "Unknown")
    {
        if (amount <= 0) return false;
        
        if (currentGold < amount)
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"金币不足: 需要 {amount}, 当前 {currentGold} (用途: {purpose})");
            }
            return false;
        }
        
        int oldGold = currentGold;
        currentGold -= amount;
        
        if (enableResourceEvents)
        {
            OnGoldChanged?.Invoke(currentGold, -amount);
            OnResourceSpent?.Invoke(ResourceType.Gold, amount);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"消耗金币: -{amount} (用途: {purpose}), 当前: {currentGold}");
        }
        
        return true;
    }
    
    /// <summary>
    /// 添加科技点
    /// </summary>
    public void AddTechPoints(int amount, string source = "Unknown")
    {
        if (amount <= 0) return;
        
        int oldTechPoints = currentTechPoints;
        currentTechPoints += amount;
        
        // 应用资源上限
        if (enableResourceCap)
        {
            currentTechPoints = Mathf.Min(currentTechPoints, maxTechPoints);
        }
        
        int actualGained = currentTechPoints - oldTechPoints;
        
        if (enableResourceEvents)
        {
            OnTechPointsChanged?.Invoke(currentTechPoints, actualGained);
            OnResourceGained?.Invoke(ResourceType.TechPoints, actualGained);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"获得科技点: +{actualGained} (来源: {source}), 当前: {currentTechPoints}");
        }
    }
    
    /// <summary>
    /// 消耗科技点
    /// </summary>
    public bool SpendTechPoints(int amount, string purpose = "Unknown")
    {
        if (amount <= 0) return false;
        
        if (currentTechPoints < amount)
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"科技点不足: 需要 {amount}, 当前 {currentTechPoints} (用途: {purpose})");
            }
            return false;
        }
        
        int oldTechPoints = currentTechPoints;
        currentTechPoints -= amount;
        
        if (enableResourceEvents)
        {
            OnTechPointsChanged?.Invoke(currentTechPoints, -amount);
            OnResourceSpent?.Invoke(ResourceType.TechPoints, amount);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"消耗科技点: -{amount} (用途: {purpose}), 当前: {currentTechPoints}");
        }
        
        return true;
    }
    
    /// <summary>
    /// 检查是否有足够的金币
    /// </summary>
    public bool HasEnoughGold(int amount)
    {
        return currentGold >= amount;
    }
    
    /// <summary>
    /// 检查是否有足够的科技点
    /// </summary>
    public bool HasEnoughTechPoints(int amount)
    {
        return currentTechPoints >= amount;
    }
    
    /// <summary>
    /// 检查是否有足够的资源
    /// </summary>
    public bool HasEnoughResources(int goldAmount, int techPointAmount)
    {
        return HasEnoughGold(goldAmount) && HasEnoughTechPoints(techPointAmount);
    }
    
    /// <summary>
    /// 消耗资源
    /// </summary>
    public bool SpendResources(int goldAmount, int techPointAmount, string purpose = "Unknown")
    {
        if (goldAmount < 0 || techPointAmount < 0) return false;
        
        if (!HasEnoughResources(goldAmount, techPointAmount))
        {
            return false;
        }
        
        bool goldSuccess = true;
        bool techPointSuccess = true;
        
        if (goldAmount > 0)
        {
            goldSuccess = SpendGold(goldAmount, purpose);
        }
        
        if (techPointAmount > 0)
        {
            techPointSuccess = SpendTechPoints(techPointAmount, purpose);
        }
        
        return goldSuccess && techPointSuccess;
    }
    
    /// <summary>
    /// 添加金币收入源
    /// </summary>
    public void AddGoldIncomeSource(string sourceName, float incomePerMinute, float multiplier = 1f)
    {
        var existingSource = goldIncomeSources.FirstOrDefault(s => s.sourceName == sourceName);
        if (existingSource != null)
        {
            existingSource.incomePerMinute = incomePerMinute;
            existingSource.multiplier = multiplier;
            existingSource.isActive = true;
        }
        else
        {
            goldIncomeSources.Add(new ResourceIncomeSource
            {
                sourceName = sourceName,
                incomePerMinute = incomePerMinute,
                multiplier = multiplier,
                isActive = true
            });
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"添加金币收入源: {sourceName}, 收入: {incomePerMinute}/分钟");
        }
    }
    
    /// <summary>
    /// 移除金币收入源
    /// </summary>
    public void RemoveGoldIncomeSource(string sourceName)
    {
        var source = goldIncomeSources.FirstOrDefault(s => s.sourceName == sourceName);
        if (source != null)
        {
            source.isActive = false;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"移除金币收入源: {sourceName}");
        }
    }
    
    /// <summary>
    /// 添加科技点收入源
    /// </summary>
    public void AddTechPointIncomeSource(string sourceName, float incomePerMinute, float multiplier = 1f)
    {
        var existingSource = techPointIncomeSources.FirstOrDefault(s => s.sourceName == sourceName);
        if (existingSource != null)
        {
            existingSource.incomePerMinute = incomePerMinute;
            existingSource.multiplier = multiplier;
            existingSource.isActive = true;
        }
        else
        {
            techPointIncomeSources.Add(new ResourceIncomeSource
            {
                sourceName = sourceName,
                incomePerMinute = incomePerMinute,
                multiplier = multiplier,
                isActive = true
            });
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"添加科技点收入源: {sourceName}, 收入: {incomePerMinute}/分钟");
        }
    }
    
    /// <summary>
    /// 移除科技点收入源
    /// </summary>
    public void RemoveTechPointIncomeSource(string sourceName)
    {
        var source = techPointIncomeSources.FirstOrDefault(s => s.sourceName == sourceName);
        if (source != null)
        {
            source.isActive = false;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"移除科技点收入源: {sourceName}");
        }
    }
    
    /// <summary>
    /// 设置资源收入源倍数
    /// </summary>
    public void SetIncomeSourceMultiplier(string sourceName, float multiplier, ResourceType resourceType)
    {
        if (resourceType == ResourceType.Gold)
        {
            var source = goldIncomeSources.FirstOrDefault(s => s.sourceName == sourceName);
            if (source != null)
            {
                source.multiplier = multiplier;
            }
        }
        else if (resourceType == ResourceType.TechPoints)
        {
            var source = techPointIncomeSources.FirstOrDefault(s => s.sourceName == sourceName);
            if (source != null)
            {
                source.multiplier = multiplier;
            }
        }
    }
    
    /// <summary>
    /// 获取金币收入源列表
    /// </summary>
    public List<ResourceIncomeSource> GetGoldIncomeSources()
    {
        return new List<ResourceIncomeSource>(goldIncomeSources);
    }
    
    /// <summary>
    /// 获取科技点收入源列表
    /// </summary>
    public List<ResourceIncomeSource> GetTechPointIncomeSources()
    {
        return new List<ResourceIncomeSource>(techPointIncomeSources);
    }
    
    /// <summary>
    /// 获取总金币收入
    /// </summary>
    public float GetTotalGoldIncome()
    {
        return CalculateTotalIncome(goldIncomeSources);
    }
    
    /// <summary>
    /// 获取总科技点收入
    /// </summary>
    public float GetTotalTechPointIncome()
    {
        return CalculateTotalIncome(techPointIncomeSources);
    }
    
    /// <summary>
    /// 设置资源上限
    /// </summary>
    public void SetResourceCap(int goldCap, int techPointCap)
    {
        maxGold = goldCap;
        maxTechPoints = techPointCap;
        
        // 如果当前资源超过上限，调整到上限
        if (enableResourceCap)
        {
            currentGold = Mathf.Min(currentGold, maxGold);
            currentTechPoints = Mathf.Min(currentTechPoints, maxTechPoints);
        }
    }
    
    /// <summary>
    /// 启用或禁用资源上限
    /// </summary>
    public void SetResourceCapEnabled(bool enabled)
    {
        enableResourceCap = enabled;
    }
    
    /// <summary>
    /// 设置全局资源倍数
    /// </summary>
    public void SetGlobalResourceMultiplier(float multiplier)
    {
        globalResourceMultiplier = multiplier;
    }
    
    /// <summary>
    /// 获取资源使用率
    /// </summary>
    public float GetResourceUsageRate(ResourceType resourceType)
    {
        if (resourceType == ResourceType.Gold)
        {
            return (float)currentGold / maxGold;
        }
        else if (resourceType == ResourceType.TechPoints)
        {
            return (float)currentTechPoints / maxTechPoints;
        }
        
        return 0f;
    }
    
    /// <summary>
    /// 重置所有资源
    /// </summary>
    public void ResetAllResources()
    {
        currentGold = 500;
        currentTechPoints = 50;
        
        goldIncomeSources.Clear();
        techPointIncomeSources.Clear();
        
        // 重新添加基础收入
        AddGoldIncomeSource("Base", baseGoldIncome);
        AddTechPointIncomeSource("Base", baseTechPointIncome);
        
        if (enableDebugMode)
        {
            Debug.Log("重置所有资源");
        }
    }
    
    /// <summary>
    /// 保存资源数据
    /// </summary>
    public ResourceSaveData SaveResourceData()
    {
        return new ResourceSaveData
        {
            gold = currentGold,
            techPoints = currentTechPoints,
            goldIncomeSources = goldIncomeSources.ToArray(),
            techPointIncomeSources = techPointIncomeSources.ToArray()
        };
    }
    
    /// <summary>
    /// 加载资源数据
    /// </summary>
    public void LoadResourceData(ResourceSaveData data)
    {
        if (data == null) return;
        
        currentGold = data.gold;
        currentTechPoints = data.techPoints;
        
        goldIncomeSources.Clear();
        techPointIncomeSources.Clear();
        
        if (data.goldIncomeSources != null)
        {
            goldIncomeSources.AddRange(data.goldIncomeSources);
        }
        
        if (data.techPointIncomeSources != null)
        {
            techPointIncomeSources.AddRange(data.techPointIncomeSources);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"加载资源数据: 金币 {currentGold}, 科技点 {currentTechPoints}");
        }
    }
}

/// <summary>
/// 资源类型
/// </summary>
public enum ResourceType
{
    Gold,
    TechPoints
}

/// <summary>
/// 资源收入源
/// </summary>
[System.Serializable]
public class ResourceIncomeSource
{
    public string sourceName;
    public float incomePerMinute;
    public float multiplier = 1f;
    public bool isActive = true;
}

/// <summary>
/// 资源保存数据
/// </summary>
[System.Serializable]
public class ResourceSaveData
{
    public int gold;
    public int techPoints;
    public ResourceIncomeSource[] goldIncomeSources;
    public ResourceIncomeSource[] techPointIncomeSources;
}
