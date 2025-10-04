using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 经济系统
/// 管理游戏中的所有经济活动，包括资源生产、消耗、交易等
/// </summary>
public class EconomySystem : MonoBehaviour
{
    [Header("经济系统配置")]
    public bool enableEconomySystem = true;
    public bool enableDebugMode = false;
    public float economyUpdateInterval = 1f; // 经济更新间隔（秒）

    [Header("基础资源配置")]
    public int startingGold = 1000;
    public int startingWood = 500;
    public int startingStone = 300;
    public int startingFood = 200;

    [Header("资源生产配置")]
    public float baseProductionRate = 1f;
    public float productionMultiplier = 1f;
    public bool enableResourceDecay = false;
    public float resourceDecayRate = 0.01f; // 每秒衰减率

    // 单例模式
    private static EconomySystem _instance;
    public static EconomySystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<EconomySystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("EconomySystem");
                    _instance = go.AddComponent<EconomySystem>();
                }
            }
            return _instance;
        }
    }

    // 资源数据
    private Dictionary<ResourceType, ResourceData> resources = new Dictionary<ResourceType, ResourceData>();
    private List<ResourceProducer> resourceProducers = new List<ResourceProducer>();
    private List<ResourceConsumer> resourceConsumers = new List<ResourceConsumer>();
    private List<EconomyTransaction> transactionHistory = new List<EconomyTransaction>();

    // 经济指标
    private EconomyMetrics economyMetrics = new EconomyMetrics();

    // 事件系统
    public static System.Action<ResourceType, int> OnResourceChanged;
    public static System.Action<EconomyTransaction> OnTransactionCompleted;
    public static System.Action OnEconomyUpdated;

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

        InitializeResources();
        InitializeEconomyMetrics();
    }

    void Start()
    {
        StartCoroutine(EconomyUpdateLoop());
        SetupEventListeners();
    }

    void Update()
    {
        if (enableEconomySystem)
        {
            UpdateResourceDecay();
        }
    }

    /// <summary>
    /// 初始化资源
    /// </summary>
    void InitializeResources()
    {
        resources.Clear();

        // 初始化基础资源
        resources[ResourceType.Gold] = new ResourceData(ResourceType.Gold, startingGold, 999999);
        resources[ResourceType.Wood] = new ResourceData(ResourceType.Wood, startingWood, 10000);
        resources[ResourceType.Stone] = new ResourceData(ResourceType.Stone, startingStone, 10000);
        resources[ResourceType.Food] = new ResourceData(ResourceType.Food, startingFood, 5000);

        // 初始化高级资源
        resources[ResourceType.Mana] = new ResourceData(ResourceType.Mana, 0, 1000);
        resources[ResourceType.Crystal] = new ResourceData(ResourceType.Crystal, 0, 1000);
        resources[ResourceType.Gems] = new ResourceData(ResourceType.Gems, 0, 100);

        if (enableDebugMode)
        {
            Debug.Log("经济系统资源初始化完成");
        }
    }

    /// <summary>
    /// 初始化经济指标
    /// </summary>
    void InitializeEconomyMetrics()
    {
        economyMetrics.totalIncome = 0;
        economyMetrics.totalExpenses = 0;
        economyMetrics.netIncome = 0;
        economyMetrics.resourceEfficiency = 1f;
        economyMetrics.economicStability = 1f;
    }

    /// <summary>
    /// 设置事件监听器
    /// </summary>
    void SetupEventListeners()
    {
        // 建筑事件
        BuildingUpgradeSystem.OnBuildingUpgraded += OnBuildingUpgraded;
        BuildingUpgradeSystem.OnBuildingConstructed += OnBuildingConstructed;

        // 单位事件
        // 注册单位生产事件等
    }

    /// <summary>
    /// 经济更新循环
    /// </summary>
    IEnumerator EconomyUpdateLoop()
    {
        while (true)
        {
            if (enableEconomySystem)
            {
                UpdateResourceProduction();
                UpdateResourceConsumption();
                UpdateEconomyMetrics();
                OnEconomyUpdated?.Invoke();
            }

            yield return new WaitForSeconds(economyUpdateInterval);
        }
    }

    /// <summary>
    /// 更新资源生产
    /// </summary>
    void UpdateResourceProduction()
    {
        foreach (ResourceProducer producer in resourceProducers)
        {
            if (producer.isActive)
            {
                float production = producer.productionRate * productionMultiplier * economyUpdateInterval;
                AddResource(producer.resourceType, Mathf.RoundToInt(production));

                economyMetrics.totalIncome += production;
            }
        }
    }

    /// <summary>
    /// 更新资源消耗
    /// </summary>
    void UpdateResourceConsumption()
    {
        foreach (ResourceConsumer consumer in resourceConsumers)
        {
            if (consumer.isActive)
            {
                float consumption = consumer.consumptionRate * economyUpdateInterval;
                if (GetResourceAmount(consumer.resourceType) >= consumption)
                {
                    RemoveResource(consumer.resourceType, Mathf.RoundToInt(consumption));
                    economyMetrics.totalExpenses += consumption;
                }
                else
                {
                    // 资源不足，停止消耗
                    consumer.isActive = false;
                    if (enableDebugMode)
                    {
                        Debug.LogWarning($"资源不足: {consumer.resourceType} 消耗停止");
                    }
                }
            }
        }
    }

    /// <summary>
    /// 更新资源衰减
    /// </summary>
    void UpdateResourceDecay()
    {
        if (!enableResourceDecay) return;

        foreach (ResourceData resource in resources.Values)
        {
            if (resource.amount > 0)
            {
                int decayAmount = Mathf.RoundToInt(resource.amount * resourceDecayRate * Time.deltaTime);
                if (decayAmount > 0)
                {
                    RemoveResource(resource.type, decayAmount);
                }
            }
        }
    }

    /// <summary>
    /// 更新经济指标
    /// </summary>
    void UpdateEconomyMetrics()
    {
        economyMetrics.netIncome = economyMetrics.totalIncome - economyMetrics.totalExpenses;

        // 计算资源效率
        float totalProduction = 0f;
        float totalConsumption = 0f;

        foreach (ResourceProducer producer in resourceProducers)
        {
            if (producer.isActive)
            {
                totalProduction += producer.productionRate;
            }
        }

        foreach (ResourceConsumer consumer in resourceConsumers)
        {
            if (consumer.isActive)
            {
                totalConsumption += consumer.consumptionRate;
            }
        }

        if (totalConsumption > 0)
        {
            economyMetrics.resourceEfficiency = totalProduction / totalConsumption;
        }

        // 计算经济稳定性（基于资源充足率）
        int sufficientResources = 0;
        foreach (ResourceData resource in resources.Values)
        {
            if (resource.amount > resource.capacity * 0.1f) // 资源量超过10%容量
            {
                sufficientResources++;
            }
        }
        economyMetrics.economicStability = (float)sufficientResources / resources.Count;
    }

    /// <summary>
    /// 获取资源数量
    /// </summary>
    public int GetResourceAmount(ResourceType resourceType)
    {
        if (resources.ContainsKey(resourceType))
        {
            return resources[resourceType].amount;
        }
        return 0;
    }

    /// <summary>
    /// 获取资源容量
    /// </summary>
    public int GetResourceCapacity(ResourceType resourceType)
    {
        if (resources.ContainsKey(resourceType))
        {
            return resources[resourceType].capacity;
        }
        return 0;
    }

    /// <summary>
    /// 添加资源
    /// </summary>
    public bool AddResource(ResourceType resourceType, int amount)
    {
        if (!resources.ContainsKey(resourceType) || amount <= 0)
        {
            return false;
        }

        ResourceData resource = resources[resourceType];
        int oldAmount = resource.amount;
        resource.amount = Mathf.Min(resource.amount + amount, resource.capacity);

        int actualAdded = resource.amount - oldAmount;

        if (actualAdded > 0)
        {
            OnResourceChanged?.Invoke(resourceType, resource.amount);

            // 记录交易
            EconomyTransaction transaction = new EconomyTransaction
            {
                type = TransactionType.Income,
                resourceType = resourceType,
                amount = actualAdded,
                timestamp = Time.time,
                description = $"资源生产: {resourceType}"
            };
            transactionHistory.Add(transaction);
            OnTransactionCompleted?.Invoke(transaction);

            if (enableDebugMode)
            {
                Debug.Log($"添加资源: {resourceType} +{actualAdded}, 当前: {resource.amount}/{resource.capacity}");
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// 移除资源
    /// </summary>
    public bool RemoveResource(ResourceType resourceType, int amount)
    {
        if (!resources.ContainsKey(resourceType) || amount <= 0)
        {
            return false;
        }

        ResourceData resource = resources[resourceType];
        int oldAmount = resource.amount;
        resource.amount = Mathf.Max(resource.amount - amount, 0);

        int actualRemoved = oldAmount - resource.amount;

        if (actualRemoved > 0)
        {
            OnResourceChanged?.Invoke(resourceType, resource.amount);

            // 记录交易
            EconomyTransaction transaction = new EconomyTransaction
            {
                type = TransactionType.Expense,
                resourceType = resourceType,
                amount = actualRemoved,
                timestamp = Time.time,
                description = $"资源消耗: {resourceType}"
            };
            transactionHistory.Add(transaction);
            OnTransactionCompleted?.Invoke(transaction);

            if (enableDebugMode)
            {
                Debug.Log($"移除资源: {resourceType} -{actualRemoved}, 当前: {resource.amount}/{resource.capacity}");
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// 检查资源是否足够
    /// </summary>
    public bool HasEnoughResources(Dictionary<ResourceType, int> requiredResources)
    {
        foreach (var kvp in requiredResources)
        {
            if (GetResourceAmount(kvp.Key) < kvp.Value)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// 消耗资源
    /// </summary>
    public bool ConsumeResources(Dictionary<ResourceType, int> resourceCosts)
    {
        if (!HasEnoughResources(resourceCosts))
        {
            return false;
        }

        foreach (var kvp in resourceCosts)
        {
            RemoveResource(kvp.Key, kvp.Value);
        }

        return true;
    }

    /// <summary>
    /// 注册资源生产者
    /// </summary>
    public void RegisterResourceProducer(ResourceProducer producer)
    {
        if (!resourceProducers.Contains(producer))
        {
            resourceProducers.Add(producer);

            if (enableDebugMode)
            {
                Debug.Log($"注册资源生产者: {producer.resourceType} 生产率: {producer.productionRate}");
            }
        }
    }

    /// <summary>
    /// 注销资源生产者
    /// </summary>
    public void UnregisterResourceProducer(ResourceProducer producer)
    {
        resourceProducers.Remove(producer);

        if (enableDebugMode)
        {
            Debug.Log($"注销资源生产者: {producer.resourceType}");
        }
    }

    /// <summary>
    /// 注册资源消费者
    /// </summary>
    public void RegisterResourceConsumer(ResourceConsumer consumer)
    {
        if (!resourceConsumers.Contains(consumer))
        {
            resourceConsumers.Add(consumer);

            if (enableDebugMode)
            {
                Debug.Log($"注册资源消费者: {consumer.resourceType} 消耗率: {consumer.consumptionRate}");
            }
        }
    }

    /// <summary>
    /// 注销资源消费者
    /// </summary>
    public void UnregisterResourceConsumer(ResourceConsumer consumer)
    {
        resourceConsumers.Remove(consumer);

        if (enableDebugMode)
        {
            Debug.Log($"注销资源消费者: {consumer.resourceType}");
        }
    }

    /// <summary>
    /// 增加资源容量
    /// </summary>
    public void IncreaseResourceCapacity(ResourceType resourceType, int amount)
    {
        if (resources.ContainsKey(resourceType))
        {
            resources[resourceType].capacity += amount;

            if (enableDebugMode)
            {
                Debug.Log($"增加资源容量: {resourceType} +{amount}, 新容量: {resources[resourceType].capacity}");
            }
        }
    }

    /// <summary>
    /// 获取资源生产率
    /// </summary>
    public float GetTotalProductionRate(ResourceType resourceType)
    {
        float totalRate = 0f;
        foreach (ResourceProducer producer in resourceProducers)
        {
            if (producer.resourceType == resourceType && producer.isActive)
            {
                totalRate += producer.productionRate;
            }
        }
        return totalRate * productionMultiplier;
    }

    /// <summary>
    /// 获取资源消耗率
    /// </summary>
    public float GetTotalConsumptionRate(ResourceType resourceType)
    {
        float totalRate = 0f;
        foreach (ResourceConsumer consumer in resourceConsumers)
        {
            if (consumer.resourceType == resourceType && consumer.isActive)
            {
                totalRate += consumer.consumptionRate;
            }
        }
        return totalRate;
    }

    /// <summary>
    /// 获取经济指标
    /// </summary>
    public EconomyMetrics GetEconomyMetrics()
    {
        return economyMetrics;
    }

    /// <summary>
    /// 获取交易历史
    /// </summary>
    public List<EconomyTransaction> GetTransactionHistory(int maxEntries = 100)
    {
        int startIndex = Mathf.Max(0, transactionHistory.Count - maxEntries);
        return transactionHistory.GetRange(startIndex, transactionHistory.Count - startIndex);
    }

    /// <summary>
    /// 重置经济系统
    /// </summary>
    public void ResetEconomySystem()
    {
        InitializeResources();
        InitializeEconomyMetrics();
        resourceProducers.Clear();
        resourceConsumers.Clear();
        transactionHistory.Clear();

        if (enableDebugMode)
        {
            Debug.Log("经济系统重置");
        }
    }

    // 事件处理方法
    void OnBuildingUpgraded(Building building, int newLevel)
    {
        // 建筑升级可能影响资源生产
        if (building is ResourceProducer producer)
        {
            producer.productionRate *= 1.2f; // 升级后生产率提升20%
        }
    }

    void OnBuildingConstructed(Building building)
    {
        // 新建筑可能成为资源生产者或消费者
        if (building is ResourceProducer producer)
        {
            RegisterResourceProducer(producer);
        }

        if (building is ResourceConsumer consumer)
        {
            RegisterResourceConsumer(consumer);
        }
    }
}

// 资源类型枚举
public enum ResourceType
{
    Gold,       // 黄金
    Wood,       // 木材
    Stone,      // 石材
    Food,       // 食物
    Mana,       // 魔法值
    Crystal,    // 水晶
    Gems        // 宝石
}

// 交易类型枚举
public enum TransactionType
{
    Income,     // 收入
    Expense,    // 支出
    Trade       // 交易
}

// 资源数据类
[System.Serializable]
public class ResourceData
{
    public ResourceType type;
    public int amount;
    public int capacity;

    public ResourceData(ResourceType type, int amount, int capacity)
    {
        this.type = type;
        this.amount = amount;
        this.capacity = capacity;
    }
}

// 资源生产者接口
public interface ResourceProducer
{
    ResourceType resourceType { get; }
    float productionRate { get; set; }
    bool isActive { get; set; }
}

// 资源消费者接口
public interface ResourceConsumer
{
    ResourceType resourceType { get; }
    float consumptionRate { get; set; }
    bool isActive { get; set; }
}

// 经济交易类
[System.Serializable]
public class EconomyTransaction
{
    public TransactionType type;
    public ResourceType resourceType;
    public int amount;
    public float timestamp;
    public string description;
}

// 经济指标类
[System.Serializable]
public class EconomyMetrics
{
    public float totalIncome;
    public float totalExpenses;
    public float netIncome;
    public float resourceEfficiency;    // 资源效率
    public float economicStability;     // 经济稳定性
}