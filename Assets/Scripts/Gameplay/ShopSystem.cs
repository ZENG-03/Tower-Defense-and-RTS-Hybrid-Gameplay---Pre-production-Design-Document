using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 商店系统
/// 管理游戏中的商店功能，包括商品购买、出售、折扣等
/// </summary>
public class ShopSystem : MonoBehaviour
{
    [Header("商店系统配置")]
    public bool enableShopSystem = true;
    public bool enableDebugMode = false;
    public float shopUpdateInterval = 5f; // 商店更新间隔（秒）

    [Header("商店配置")]
    public int maxShopItems = 20;
    public float basePriceMultiplier = 1f;
    public float priceFluctuationRate = 0.1f; // 价格波动率
    public bool enableDynamicPricing = true;

    // 单例模式
    private static ShopSystem _instance;
    public static ShopSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<ShopSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("ShopSystem");
                    _instance = go.AddComponent<ShopSystem>();
                }
            }
            return _instance;
        }
    }

    // 商店数据
    private List<ShopItem> availableItems = new List<ShopItem>();
    private List<ShopCategory> shopCategories = new List<ShopCategory>();
    private Dictionary<string, ShopTransaction> transactionHistory = new Dictionary<string, ShopTransaction>();

    // 商店状态
    private ShopMetrics shopMetrics = new ShopMetrics();
    private float lastUpdateTime;

    // 事件系统
    public static System.Action<ShopItem> OnItemPurchased;
    public static System.Action<ShopItem> OnItemSold;
    public static System.Action OnShopUpdated;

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

        InitializeShopCategories();
        InitializeShopItems();
    }

    void Start()
    {
        StartCoroutine(ShopUpdateLoop());
        lastUpdateTime = Time.time;
    }

    /// <summary>
    /// 初始化商店类别
    /// </summary>
    void InitializeShopCategories()
    {
        shopCategories.Clear();

        shopCategories.Add(new ShopCategory
        {
            id = "units",
            name = "单位",
            description = "各种战斗单位",
            iconPath = "Icons/Units",
            isEnabled = true
        });

        shopCategories.Add(new ShopCategory
        {
            id = "buildings",
            name = "建筑",
            description = "防御和生产建筑",
            iconPath = "Icons/Buildings",
            isEnabled = true
        });

        shopCategories.Add(new ShopCategory
        {
            id = "upgrades",
            name = "升级",
            description = "单位和建筑升级",
            iconPath = "Icons/Upgrades",
            isEnabled = true
        });

        shopCategories.Add(new ShopCategory
        {
            id = "resources",
            name = "资源",
            description = "基础资源包",
            iconPath = "Icons/Resources",
            isEnabled = true
        });

        shopCategories.Add(new ShopCategory
        {
            id = "special",
            name = "特殊物品",
            description = "稀有物品和消耗品",
            iconPath = "Icons/Special",
            isEnabled = true
        });
    }

    /// <summary>
    /// 初始化商店物品
    /// </summary>
    void InitializeShopItems()
    {
        availableItems.Clear();

        // 单位物品
        availableItems.Add(new ShopItem
        {
            id = "warrior_unit",
            name = "战士",
            description = "基础近战单位",
            categoryId = "units",
            price = new Dictionary<ResourceType, int> { { ResourceType.Gold, 100 } },
            itemType = ShopItemType.Unit,
            unitPrefab = null, // 需要在编辑器中设置
            isAvailable = true,
            stock = -1, // 无限库存
            rarity = ItemRarity.Common
        });

        availableItems.Add(new ShopItem
        {
            id = "archer_unit",
            name = "弓箭手",
            description = "远程攻击单位",
            categoryId = "units",
            price = new Dictionary<ResourceType, int> { { ResourceType.Gold, 150 } },
            itemType = ShopItemType.Unit,
            unitPrefab = null,
            isAvailable = true,
            stock = -1,
            rarity = ItemRarity.Common
        });

        // 建筑物品
        availableItems.Add(new ShopItem
        {
            id = "tower_basic",
            name = "基础塔",
            description = "基础防御塔",
            categoryId = "buildings",
            price = new Dictionary<ResourceType, int> { { ResourceType.Gold, 200 }, { ResourceType.Wood, 50 } },
            itemType = ShopItemType.Building,
            buildingPrefab = null,
            isAvailable = true,
            stock = -1,
            rarity = ItemRarity.Common
        });

        // 升级物品
        availableItems.Add(new ShopItem
        {
            id = "damage_upgrade",
            name = "伤害升级",
            description = "提升所有单位的伤害",
            categoryId = "upgrades",
            price = new Dictionary<ResourceType, int> { { ResourceType.Gold, 300 } },
            itemType = ShopItemType.Upgrade,
            upgradeType = UpgradeType.Damage,
            upgradeValue = 1.2f,
            isAvailable = true,
            stock = 5,
            rarity = ItemRarity.Rare
        });

        // 资源物品
        availableItems.Add(new ShopItem
        {
            id = "resource_pack_small",
            name = "小资源包",
            description = "少量基础资源",
            categoryId = "resources",
            price = new Dictionary<ResourceType, int> { { ResourceType.Gems, 10 } },
            itemType = ShopItemType.ResourcePack,
            resourceRewards = new Dictionary<ResourceType, int>
            {
                { ResourceType.Gold, 500 },
                { ResourceType.Wood, 200 },
                { ResourceType.Stone, 150 }
            },
            isAvailable = true,
            stock = -1,
            rarity = ItemRarity.Common
        });

        if (enableDebugMode)
        {
            Debug.Log($"商店物品初始化完成，共 {availableItems.Count} 个物品");
        }
    }

    /// <summary>
    /// 商店更新循环
    /// </summary>
    IEnumerator ShopUpdateLoop()
    {
        while (true)
        {
            if (enableShopSystem && enableDynamicPricing)
            {
                UpdateDynamicPricing();
                OnShopUpdated?.Invoke();
            }

            yield return new WaitForSeconds(shopUpdateInterval);
        }
    }

    /// <summary>
    /// 更新动态定价
    /// </summary>
    void UpdateDynamicPricing()
    {
        foreach (ShopItem item in availableItems)
        {
            if (item.isAvailable && item.dynamicPricing)
            {
                // 基于稀有度和市场供需调整价格
                float rarityMultiplier = GetRarityMultiplier(item.rarity);
                float marketMultiplier = Random.Range(0.9f, 1.1f); // 简单的市场波动

                item.currentPriceMultiplier = basePriceMultiplier * rarityMultiplier * marketMultiplier;

                // 限制价格波动范围
                item.currentPriceMultiplier = Mathf.Clamp(item.currentPriceMultiplier,
                    1f - priceFluctuationRate, 1f + priceFluctuationRate);
            }
        }

        lastUpdateTime = Time.time;
    }

    /// <summary>
    /// 获取稀有度倍率
    /// </summary>
    float GetRarityMultiplier(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Common: return 1f;
            case ItemRarity.Uncommon: return 1.2f;
            case ItemRarity.Rare: return 1.5f;
            case ItemRarity.Epic: return 2f;
            case ItemRarity.Legendary: return 3f;
            default: return 1f;
        }
    }

    /// <summary>
    /// 获取可用物品
    /// </summary>
    public List<ShopItem> GetAvailableItems(string categoryId = null)
    {
        List<ShopItem> items = new List<ShopItem>();

        foreach (ShopItem item in availableItems)
        {
            if (item.isAvailable && (categoryId == null || item.categoryId == categoryId))
            {
                // 检查库存
                if (item.stock == -1 || item.stock > 0)
                {
                    items.Add(item);
                }
            }
        }

        return items;
    }

    /// <summary>
    /// 获取商店类别
    /// </summary>
    public List<ShopCategory> GetShopCategories()
    {
        return new List<ShopCategory>(shopCategories);
    }

    /// <summary>
    /// 购买物品
    /// </summary>
    public bool PurchaseItem(string itemId)
    {
        ShopItem item = GetItemById(itemId);
        if (item == null || !item.isAvailable)
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"物品不可用: {itemId}");
            }
            return false;
        }

        // 检查库存
        if (item.stock != -1 && item.stock <= 0)
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"物品缺货: {itemId}");
            }
            return false;
        }

        // 计算实际价格
        Dictionary<ResourceType, int> actualPrice = CalculateActualPrice(item);

        // 检查资源是否足够
        if (!EconomySystem.Instance.HasEnoughResources(actualPrice))
        {
            if (enableDebugMode)
            {
                Debug.LogWarning($"资源不足，无法购买: {itemId}");
            }
            return false;
        }

        // 消耗资源
        if (!EconomySystem.Instance.ConsumeResources(actualPrice))
        {
            return false;
        }

        // 给予物品
        if (!GrantItemReward(item))
        {
            // 如果给予失败，退还资源
            foreach (var kvp in actualPrice)
            {
                EconomySystem.Instance.AddResource(kvp.Key, kvp.Value);
            }
            return false;
        }

        // 减少库存
        if (item.stock != -1)
        {
            item.stock--;
        }

        // 记录交易
        string transactionId = System.Guid.NewGuid().ToString();
        ShopTransaction transaction = new ShopTransaction
        {
            id = transactionId,
            itemId = itemId,
            itemName = item.name,
            price = actualPrice,
            timestamp = Time.time,
            type = TransactionType.Purchase
        };
        transactionHistory[transactionId] = transaction;

        // 更新统计
        shopMetrics.totalSales++;
        shopMetrics.totalRevenue += GetTotalPriceValue(actualPrice);

        OnItemPurchased?.Invoke(item);

        if (enableDebugMode)
        {
            Debug.Log($"物品购买成功: {item.name}");
        }

        return true;
    }

    /// <summary>
    /// 出售物品
    /// </summary>
    public bool SellItem(string itemId, int quantity = 1)
    {
        ShopItem item = GetItemById(itemId);
        if (item == null)
        {
            return false;
        }

        // 计算出售价格（购买价格的70%）
        Dictionary<ResourceType, int> sellPrice = CalculateActualPrice(item);
        foreach (var key in sellPrice.Keys.ToArray())
        {
            sellPrice[key] = Mathf.RoundToInt(sellPrice[key] * 0.7f);
        }

        // 给予资源
        foreach (var kvp in sellPrice)
        {
            EconomySystem.Instance.AddResource(kvp.Key, kvp.Value * quantity);
        }

        // 记录交易
        string transactionId = System.Guid.NewGuid().ToString();
        ShopTransaction transaction = new ShopTransaction
        {
            id = transactionId,
            itemId = itemId,
            itemName = item.name,
            price = sellPrice,
            timestamp = Time.time,
            type = TransactionType.Sale
        };
        transactionHistory[transactionId] = transaction;

        // 更新统计
        shopMetrics.totalPurchases++;
        shopMetrics.totalSpent += GetTotalPriceValue(sellPrice);

        OnItemSold?.Invoke(item);

        if (enableDebugMode)
        {
            Debug.Log($"物品出售成功: {item.name} x{quantity}");
        }

        return true;
    }

    /// <summary>
    /// 计算实际价格
    /// </summary>
    Dictionary<ResourceType, int> CalculateActualPrice(ShopItem item)
    {
        Dictionary<ResourceType, int> actualPrice = new Dictionary<ResourceType, int>();

        foreach (var kvp in item.price)
        {
            actualPrice[kvp.Key] = Mathf.RoundToInt(kvp.Value * item.currentPriceMultiplier);
        }

        return actualPrice;
    }

    /// <summary>
    /// 给予物品奖励
    /// </summary>
    bool GrantItemReward(ShopItem item)
    {
        switch (item.itemType)
        {
            case ShopItemType.Unit:
                return SpawnUnit(item);
            case ShopItemType.Building:
                return PlaceBuilding(item);
            case ShopItemType.Upgrade:
                return ApplyUpgrade(item);
            case ShopItemType.ResourcePack:
                return GrantResources(item);
            case ShopItemType.Consumable:
                return GrantConsumable(item);
            default:
                return false;
        }
    }

    // 物品奖励实现（简化版本）
    bool SpawnUnit(ShopItem item) { return true; }
    bool PlaceBuilding(ShopItem item) { return true; }
    bool ApplyUpgrade(ShopItem item) { return true; }

    bool GrantResources(ShopItem item)
    {
        if (item.resourceRewards != null)
        {
            foreach (var kvp in item.resourceRewards)
            {
                EconomySystem.Instance.AddResource(kvp.Key, kvp.Value);
            }
            return true;
        }
        return false;
    }

    bool GrantConsumable(ShopItem item) { return true; }

    /// <summary>
    /// 获取物品总价价值
    /// </summary>
    int GetTotalPriceValue(Dictionary<ResourceType, int> price)
    {
        int total = 0;
        foreach (var kvp in price)
        {
            // 简单的价值计算，实际应该有资源价值表
            switch (kvp.Key)
            {
                case ResourceType.Gold: total += kvp.Value; break;
                case ResourceType.Gems: total += kvp.Value * 100; break;
                default: total += kvp.Value; break;
            }
        }
        return total;
    }

    /// <summary>
    /// 通过ID获取物品
    /// </summary>
    public ShopItem GetItemById(string itemId)
    {
        return availableItems.Find(item => item.id == itemId);
    }

    /// <summary>
    /// 获取商店统计
    /// </summary>
    public ShopMetrics GetShopMetrics()
    {
        return shopMetrics;
    }

    /// <summary>
    /// 获取交易历史
    /// </summary>
    public List<ShopTransaction> GetTransactionHistory(int maxEntries = 50)
    {
        List<ShopTransaction> history = new List<ShopTransaction>(transactionHistory.Values);
        history.Sort((a, b) => b.timestamp.CompareTo(a.timestamp)); // 按时间倒序

        if (history.Count > maxEntries)
        {
            history = history.GetRange(0, maxEntries);
        }

        return history;
    }

    /// <summary>
    /// 添加商店物品
    /// </summary>
    public void AddShopItem(ShopItem item)
    {
        if (GetItemById(item.id) == null)
        {
            availableItems.Add(item);

            if (enableDebugMode)
            {
                Debug.Log($"添加商店物品: {item.name}");
            }
        }
    }

    /// <summary>
    /// 移除商店物品
    /// </summary>
    public void RemoveShopItem(string itemId)
    {
        ShopItem item = GetItemById(itemId);
        if (item != null)
        {
            availableItems.Remove(item);

            if (enableDebugMode)
            {
                Debug.Log($"移除商店物品: {item.name}");
            }
        }
    }

    /// <summary>
    /// 重置商店系统
    /// </summary>
    public void ResetShopSystem()
    {
        InitializeShopItems();
        transactionHistory.Clear();
        shopMetrics = new ShopMetrics();

        if (enableDebugMode)
        {
            Debug.Log("商店系统重置");
        }
    }
}

// 商店物品类
[System.Serializable]
public class ShopItem
{
    public string id;
    public string name;
    public string description;
    public string categoryId;
    public Dictionary<ResourceType, int> price;
    public ShopItemType itemType;
    public ItemRarity rarity;
    public bool isAvailable;
    public int stock; // -1表示无限库存
    public bool dynamicPricing = true;
    public float currentPriceMultiplier = 1f;

    // 物品特定数据
    public GameObject unitPrefab;
    public GameObject buildingPrefab;
    public UpgradeType upgradeType;
    public float upgradeValue;
    public Dictionary<ResourceType, int> resourceRewards;
    public string consumableEffect;
}

// 商店类别类
[System.Serializable]
public class ShopCategory
{
    public string id;
    public string name;
    public string description;
    public string iconPath;
    public bool isEnabled;
}

// 商店交易类
[System.Serializable]
public class ShopTransaction
{
    public string id;
    public string itemId;
    public string itemName;
    public Dictionary<ResourceType, int> price;
    public float timestamp;
    public TransactionType type;
}

// 商店统计类
[System.Serializable]
public class ShopMetrics
{
    public int totalSales;
    public int totalPurchases;
    public float totalRevenue;
    public float totalSpent;
    public float netProfit;
}

// 枚举定义
public enum ShopItemType
{
    Unit,
    Building,
    Upgrade,
    ResourcePack,
    Consumable
}

public enum ItemRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

public enum UpgradeType
{
    Damage,
    Health,
    Speed,
    Range,
    Production
}