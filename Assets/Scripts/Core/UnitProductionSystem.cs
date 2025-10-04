using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 单位生产系统
/// 管理所有生产建筑的单位生产逻辑，包括生产队列、资源消耗和生产时间
/// </summary>
public class UnitProductionSystem : MonoBehaviour
{
    [Header("生产系统配置")]
    public bool enableDebugMode = false;
    public float globalProductionSpeedMultiplier = 1.0f;
    public bool enableProductionEffects = true;
    
    [Header("生产效果配置")]
    public GameObject productionEffectPrefab;
    public AudioClip productionStartSound;
    public AudioClip productionCompleteSound;
    
    // 单例模式
    private static UnitProductionSystem _instance;
    public static UnitProductionSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<UnitProductionSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("UnitProductionSystem");
                    _instance = go.AddComponent<UnitProductionSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 生产数据缓存
    private Dictionary<Building, ProductionData> productionDataCache = new Dictionary<Building, ProductionData>();
    private Queue<ProductionEvent> productionEventQueue = new Queue<ProductionEvent>();
    
    // 事件系统
    public static System.Action<Building, UnitType> OnProductionStarted;
    public static System.Action<Building, UnitType, Unit> OnProductionCompleted;
    public static System.Action<Building> OnProductionCancelled;
    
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
        ProcessProductionQueue();
        UpdateProductionProgress();
    }
    
    /// <summary>
    /// 处理生产队列
    /// </summary>
    void ProcessProductionQueue()
    {
        while (productionEventQueue.Count > 0)
        {
            ProductionEvent productionEvent = productionEventQueue.Dequeue();
            ExecuteProduction(productionEvent);
        }
    }
    
    /// <summary>
    /// 更新生产进度
    /// </summary>
    void UpdateProductionProgress()
    {
        var buildingsToRemove = new List<Building>();
        
        foreach (var kvp in productionDataCache)
        {
            Building building = kvp.Key;
            ProductionData data = kvp.Value;
            
            if (building == null)
            {
                buildingsToRemove.Add(building);
                continue;
            }
            
            if (data.isProducing && data.productionQueue.Count > 0)
            {
                data.currentProductionTime += Time.deltaTime * globalProductionSpeedMultiplier * building.productionSpeedMultiplier;
                
                // 检查是否生产完成
                UnitType currentUnitType = data.productionQueue[0];
                float requiredTime = GetProductionTime(building, currentUnitType);
                
                if (data.currentProductionTime >= requiredTime)
                {
                    CompleteProduction(building, data, currentUnitType);
                }
            }
        }
        
        // 清理无效建筑
        foreach (var building in buildingsToRemove)
        {
            productionDataCache.Remove(building);
        }
    }
    
    /// <summary>
    /// 添加单位到生产队列
    /// </summary>
    public bool AddToProductionQueue(Building building, UnitType unitType)
    {
        if (building == null) return false;
        
        // 检查是否可以生产
        if (!CanProduce(building, unitType))
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"无法生产单位 {unitType} 在建筑 {building.name}");
            }
            return false;
        }
        
        // 消耗资源
        if (!ConsumeProductionResources(building, unitType))
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"资源不足，无法生产单位 {unitType}");
            }
            return false;
        }
        
        // 获取或创建生产数据
        if (!productionDataCache.ContainsKey(building))
        {
            productionDataCache[building] = new ProductionData();
        }
        
        ProductionData data = productionDataCache[building];
        
        // 添加到生产队列
        data.productionQueue.Add(unitType);
        
        // 如果当前没有在生产，开始生产
        if (!data.isProducing)
        {
            StartProduction(building, data);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"添加单位 {unitType} 到建筑 {building.name} 的生产队列");
        }
        
        return true;
    }
    
    /// <summary>
    /// 取消生产
    /// </summary>
    public bool CancelProduction(Building building, int queueIndex)
    {
        if (building == null) return false;
        
        if (!productionDataCache.ContainsKey(building)) return false;
        
        ProductionData data = productionDataCache[building];
        
        if (queueIndex < 0 || queueIndex >= data.productionQueue.Count) return false;
        
        // 如果是当前正在生产的单位，需要特殊处理
        if (queueIndex == 0 && data.isProducing)
        {
            // 退还部分资源
            UnitType unitType = data.productionQueue[0];
            RefundProductionResources(building, unitType, data.currentProductionTime / GetProductionTime(building, unitType));
            
            // 停止当前生产
            data.isProducing = false;
            data.currentProductionTime = 0f;
        }
        else
        {
            // 退还全部资源
            UnitType unitType = data.productionQueue[queueIndex];
            RefundProductionResources(building, unitType, 1f);
        }
        
        // 从队列中移除
        data.productionQueue.RemoveAt(queueIndex);
        
        // 如果队列不为空且当前没有在生产，开始下一个生产
        if (data.productionQueue.Count > 0 && !data.isProducing)
        {
            StartProduction(building, data);
        }
        
        OnProductionCancelled?.Invoke(building);
        
        if (enableDebugMode)
        {
            Debug.Log($"取消生产建筑 {building.name} 队列中的第 {queueIndex} 个单位");
        }
        
        return true;
    }
    
    /// <summary>
    /// 开始生产
    /// </summary>
    void StartProduction(Building building, ProductionData data)
    {
        if (data.productionQueue.Count == 0) return;
        
        UnitType unitType = data.productionQueue[0];
        
        data.isProducing = true;
        data.currentProductionTime = 0f;
        data.startTime = Time.time;
        
        // 播放生产开始效果
        if (enableProductionEffects)
        {
            PlayProductionStartEffect(building, unitType);
        }
        
        OnProductionStarted?.Invoke(building, unitType);
        
        if (enableDebugMode)
        {
            Debug.Log($"开始生产单位 {unitType} 在建筑 {building.name}");
        }
    }
    
    /// <summary>
    /// 完成生产
    /// </summary>
    void CompleteProduction(Building building, ProductionData data, UnitType unitType)
    {
        if (building == null) return;
        
        // 生成单位
        Unit newUnit = SpawnUnit(building, unitType);
        
        if (newUnit != null)
        {
            // 播放生产完成效果
            if (enableProductionEffects)
            {
                PlayProductionCompleteEffect(building, newUnit);
            }
            
            OnProductionCompleted?.Invoke(building, unitType, newUnit);
            
            if (enableDebugMode)
            {
                Debug.Log($"完成生产单位 {unitType} 在建筑 {building.name}");
            }
        }
        
        // 从队列中移除已完成的单位
        data.productionQueue.RemoveAt(0);
        data.isProducing = false;
        data.currentProductionTime = 0f;
        
        // 如果队列不为空，开始下一个生产
        if (data.productionQueue.Count > 0)
        {
            StartProduction(building, data);
        }
    }
    
    /// <summary>
    /// 检查是否可以生产
    /// </summary>
    bool CanProduce(Building building, UnitType unitType)
    {
        if (building == null) return false;
        
        // 检查建筑类型是否支持生产
        if (!building.isProductionBuilding) return false;
        
        // 检查建筑是否解锁了该单位类型
        if (!IsUnitTypeUnlocked(building, unitType)) return false;
        
        // 检查生产队列是否已满
        if (productionDataCache.ContainsKey(building))
        {
            ProductionData data = productionDataCache[building];
            if (data.productionQueue.Count >= building.maxQueueSize) return false;
        }
        
        // 检查建筑是否正在升级
        if (BuildingUpgradeSystem.Instance != null && BuildingUpgradeSystem.Instance.IsUpgrading(building))
        {
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// 检查单位类型是否已解锁
    /// </summary>
    bool IsUnitTypeUnlocked(Building building, UnitType unitType)
    {
        // 根据建筑类型和等级检查是否解锁了该单位类型
        switch (building.buildingType)
        {
            case BuildingType.Barracks:
                return IsInfantryUnlocked(building, unitType);
                
            case BuildingType.Factory:
                return IsVehicleUnlocked(building, unitType);
                
            case BuildingType.Airfield:
                return IsAircraftUnlocked(building, unitType);
                
            default:
                return false;
        }
    }
    
    /// <summary>
    /// 检查步兵是否解锁
    /// </summary>
    bool IsInfantryUnlocked(Building building, UnitType unitType)
    {
        switch (unitType)
        {
            case UnitType.Infantry:
                return building.currentLevel >= 1;
                
            case UnitType.Engineer:
                return building.currentLevel >= 2;
                
            case UnitType.Specialist:
                return building.currentLevel >= 3;
                
            default:
                return false;
        }
    }
    
    /// <summary>
    /// 检查载具是否解锁
    /// </summary>
    bool IsVehicleUnlocked(Building building, UnitType unitType)
    {
        switch (unitType)
        {
            case UnitType.Tank:
                return building.currentLevel >= 1;
                
            case UnitType.HeavyTank:
                return building.currentLevel >= 2;
                
            case UnitType.Artillery:
                return building.currentLevel >= 3;
                
            default:
                return false;
        }
    }
    
    /// <summary>
    /// 检查飞行器是否解锁
    /// </summary>
    bool IsAircraftUnlocked(Building building, UnitType unitType)
    {
        switch (unitType)
        {
            case UnitType.Fighter:
                return building.currentLevel >= 1;
                
            case UnitType.Bomber:
                return building.currentLevel >= 2;
                
            case UnitType.Transport:
                return building.currentLevel >= 3;
                
            default:
                return false;
        }
    }
    
    /// <summary>
    /// 消耗生产资源
    /// </summary>
    bool ConsumeProductionResources(Building building, UnitType unitType)
    {
        if (ResourceManager.Instance == null) return false;
        
        int requiredGold = GetProductionCost(building, unitType);
        
        if (ResourceManager.Instance.GetGold() >= requiredGold)
        {
            ResourceManager.Instance.SpendGold(requiredGold);
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 退还生产资源
    /// </summary>
    void RefundProductionResources(Building building, UnitType unitType, float refundRatio)
    {
        if (ResourceManager.Instance == null) return;
        
        int refundGold = Mathf.RoundToInt(GetProductionCost(building, unitType) * refundRatio);
        ResourceManager.Instance.AddGold(refundGold);
    }
    
    /// <summary>
    /// 获取生产成本
    /// </summary>
    int GetProductionCost(Building building, UnitType unitType)
    {
        // 基础成本
        int baseCost = GetBaseUnitCost(unitType);
        
        // 建筑等级影响成本
        float levelMultiplier = 1f - (building.currentLevel - 1) * 0.1f; // 每级减少10%成本
        
        return Mathf.RoundToInt(baseCost * levelMultiplier);
    }
    
    /// <summary>
    /// 获取基础单位成本
    /// </summary>
    int GetBaseUnitCost(UnitType unitType)
    {
        switch (unitType)
        {
            case UnitType.Infantry:
                return 50;
            case UnitType.Engineer:
                return 75;
            case UnitType.Specialist:
                return 100;
            case UnitType.Tank:
                return 150;
            case UnitType.HeavyTank:
                return 250;
            case UnitType.Artillery:
                return 200;
            case UnitType.Fighter:
                return 200;
            case UnitType.Bomber:
                return 300;
            case UnitType.Transport:
                return 250;
            default:
                return 100;
        }
    }
    
    /// <summary>
    /// 获取生产时间
    /// </summary>
    float GetProductionTime(Building building, UnitType unitType)
    {
        // 基础生产时间
        float baseTime = GetBaseUnitProductionTime(unitType);
        
        // 建筑等级影响生产时间
        float levelMultiplier = 1f - (building.currentLevel - 1) * 0.15f; // 每级减少15%生产时间
        
        return baseTime * levelMultiplier;
    }
    
    /// <summary>
    /// 获取基础单位生产时间
    /// </summary>
    float GetBaseUnitProductionTime(UnitType unitType)
    {
        switch (unitType)
        {
            case UnitType.Infantry:
                return 15f;
            case UnitType.Engineer:
                return 20f;
            case UnitType.Specialist:
                return 25f;
            case UnitType.Tank:
                return 45f;
            case UnitType.HeavyTank:
                return 60f;
            case UnitType.Artillery:
                return 50f;
            case UnitType.Fighter:
                return 40f;
            case UnitType.Bomber:
                return 55f;
            case UnitType.Transport:
                return 50f;
            default:
                return 30f;
        }
    }
    
    /// <summary>
    /// 生成单位
    /// </summary>
    Unit SpawnUnit(Building building, UnitType unitType)
    {
        if (building == null) return null;
        
        // 获取单位预制体
        GameObject unitPrefab = GetUnitPrefab(unitType);
        if (unitPrefab == null) return null;
        
        // 计算生成位置
        Vector3 spawnPosition = GetSpawnPosition(building);
        
        // 实例化单位
        GameObject unitObject = Instantiate(unitPrefab, spawnPosition, Quaternion.identity);
        Unit unit = unitObject.GetComponent<Unit>();
        
        if (unit != null)
        {
            // 设置单位属性
            unit.team = building.team;
            unit.unitType = unitType;
            
            // 初始化单位
            unit.Initialize();
        }
        
        return unit;
    }
    
    /// <summary>
    /// 获取单位预制体
    /// </summary>
    GameObject GetUnitPrefab(UnitType unitType)
    {
        // 这里需要根据实际项目实现
        // 从Resources或Addressables加载单位预制体
        return null; // 临时返回null
    }
    
    /// <summary>
    /// 获取生成位置
    /// </summary>
    Vector3 GetSpawnPosition(Building building)
    {
        // 在建筑周围找一个合适的生成位置
        Vector3 buildingPos = building.transform.position;
        
        // 简单的生成位置计算
        float spawnDistance = 2f;
        Vector3 randomOffset = new Vector3(
            Random.Range(-spawnDistance, spawnDistance),
            0f,
            Random.Range(-spawnDistance, spawnDistance)
        );
        
        return buildingPos + randomOffset;
    }
    
    /// <summary>
    /// 播放生产开始效果
    /// </summary>
    void PlayProductionStartEffect(Building building, UnitType unitType)
    {
        if (productionEffectPrefab != null)
        {
            GameObject effect = Instantiate(productionEffectPrefab, building.transform.position, Quaternion.identity);
            Destroy(effect, 3f);
        }
        
        if (productionStartSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(productionStartSound, building.transform.position);
        }
    }
    
    /// <summary>
    /// 播放生产完成效果
    /// </summary>
    void PlayProductionCompleteEffect(Building building, Unit unit)
    {
        if (productionCompleteSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(productionCompleteSound, unit.transform.position);
        }
        
        // 播放生产完成特效
        if (productionEffectPrefab != null)
        {
            GameObject effect = Instantiate(productionEffectPrefab, unit.transform.position, Quaternion.identity);
            Destroy(effect, 2f);
        }
    }
    
    /// <summary>
    /// 获取生产进度
    /// </summary>
    public float GetProductionProgress(Building building)
    {
        if (building == null) return 0f;
        
        if (!productionDataCache.ContainsKey(building)) return 0f;
        
        ProductionData data = productionDataCache[building];
        if (!data.isProducing || data.productionQueue.Count == 0) return 0f;
        
        UnitType currentUnitType = data.productionQueue[0];
        float requiredTime = GetProductionTime(building, currentUnitType);
        
        return data.currentProductionTime / requiredTime;
    }
    
    /// <summary>
    /// 获取生产队列
    /// </summary>
    public List<UnitType> GetProductionQueue(Building building)
    {
        if (building == null) return new List<UnitType>();
        
        if (productionDataCache.ContainsKey(building))
        {
            return new List<UnitType>(productionDataCache[building].productionQueue);
        }
        
        return new List<UnitType>();
    }
    
    /// <summary>
    /// 检查是否正在生产
    /// </summary>
    public bool IsProducing(Building building)
    {
        if (building == null) return false;
        
        if (!productionDataCache.ContainsKey(building)) return false;
        
        return productionDataCache[building].isProducing;
    }
    
    /// <summary>
    /// 获取生产数据
    /// </summary>
    public ProductionData GetProductionData(Building building)
    {
        if (building == null) return null;
        
        if (productionDataCache.ContainsKey(building))
        {
            return productionDataCache[building];
        }
        
        return null;
    }
    
    /// <summary>
    /// 注册建筑到生产系统
    /// </summary>
    public void RegisterBuilding(Building building)
    {
        if (building == null) return;
        
        if (!productionDataCache.ContainsKey(building))
        {
            productionDataCache[building] = new ProductionData();
        }
    }
    
    /// <summary>
    /// 从生产系统注销建筑
    /// </summary>
    public void UnregisterBuilding(Building building)
    {
        if (building == null) return;
        
        productionDataCache.Remove(building);
    }
}

/// <summary>
/// 生产数据
/// </summary>
[System.Serializable]
public class ProductionData
{
    public List<UnitType> productionQueue = new List<UnitType>();
    public float currentProductionTime = 0f;
    public bool isProducing = false;
    public float startTime = 0f;
}

/// <summary>
/// 生产事件
/// </summary>
[System.Serializable]
public class ProductionEvent
{
    public Building building;
    public UnitType unitType;
    public float productionTime;
}
