using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 物品系统
/// 管理游戏中的所有物品、装备和消耗品
/// </summary>
public class ItemSystem : MonoBehaviour
{
    [Header("物品系统配置")]
    public bool enableDebugMode = false;
    public int maxStackSize = 99;

    // 单例模式
    private static ItemSystem _instance;
    public static ItemSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<ItemSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("ItemSystem");
                    _instance = go.AddComponent<ItemSystem>();
                }
            }
            return _instance;
        }
    }

    // 物品数据库
    private Dictionary<string, ItemData> itemDatabase = new Dictionary<string, ItemData>();

    // 事件系统
    public static System.Action<string, int> OnItemAdded;
    public static System.Action<string, int> OnItemRemoved;
    public static System.Action<string> OnItemUsed;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeItemDatabase();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 初始化物品数据库
    /// </summary>
    void InitializeItemDatabase()
    {
        // 消耗品
        RegisterItem(new ItemData
        {
            id = "health_potion",
            name = "生命药水",
            description = "恢复100点生命值",
            type = ItemType.Consumable,
            rarity = ItemRarity.Common,
            maxStack = 10,
            iconPath = "Icons/health_potion",
            useEffect = "restore_health:100"
        });

        RegisterItem(new ItemData
        {
            id = "mana_potion",
            name = "魔法药水",
            description = "恢复50点魔法值",
            type = ItemType.Consumable,
            rarity = ItemRarity.Common,
            maxStack = 10,
            iconPath = "Icons/mana_potion",
            useEffect = "restore_mana:50"
        });

        // 装备
        RegisterItem(new ItemData
        {
            id = "sword_basic",
            name = "基础剑",
            description = "一把普通的剑",
            type = ItemType.Weapon,
            rarity = ItemRarity.Common,
            maxStack = 1,
            iconPath = "Icons/sword_basic",
            equipmentStats = new Dictionary<string, float> { { "attack", 10 } }
        });

        RegisterItem(new ItemData
        {
            id = "shield_basic",
            name = "基础盾牌",
            description = "一个普通的盾牌",
            type = ItemType.Armor,
            rarity = ItemRarity.Common,
            maxStack = 1,
            iconPath = "Icons/shield_basic",
            equipmentStats = new Dictionary<string, float> { { "defense", 5 } }
        });

        // 材料
        RegisterItem(new ItemData
        {
            id = "wood",
            name = "木材",
            description = "用于建造的木材",
            type = ItemType.Material,
            rarity = ItemRarity.Common,
            maxStack = 100,
            iconPath = "Icons/wood"
        });

        RegisterItem(new ItemData
        {
            id = "iron",
            name = "铁矿",
            description = "用于锻造的铁矿石",
            type = ItemType.Material,
            rarity = ItemRarity.Common,
            maxStack = 50,
            iconPath = "Icons/iron"
        });

        Debug.Log($"物品数据库初始化完成，共注册 {itemDatabase.Count} 个物品");
    }

    /// <summary>
    /// 注册物品到数据库
    /// </summary>
    public void RegisterItem(ItemData itemData)
    {
        if (!itemDatabase.ContainsKey(itemData.id))
        {
            itemDatabase[itemData.id] = itemData;
            if (enableDebugMode)
                Debug.Log($"注册物品: {itemData.name} ({itemData.id})");
        }
    }

    /// <summary>
    /// 获取物品数据
    /// </summary>
    public ItemData GetItemData(string itemId)
    {
        return itemDatabase.ContainsKey(itemId) ? itemDatabase[itemId] : null;
    }

    /// <summary>
    /// 使用物品
    /// </summary>
    public bool UseItem(string itemId, int count = 1)
    {
        ItemData item = GetItemData(itemId);
        if (item == null || item.type != ItemType.Consumable)
            return false;

        // 检查玩家是否拥有足够的物品
        if (InventorySystem.Instance != null)
        {
            if (!InventorySystem.Instance.HasItem(itemId, count))
                return false;

            // 移除物品
            InventorySystem.Instance.RemoveItem(itemId, count);
        }

        // 应用物品效果
        ApplyItemEffect(item);

        OnItemUsed?.Invoke(itemId);
        return true;
    }

    /// <summary>
    /// 应用物品效果
    /// </summary>
    private void ApplyItemEffect(ItemData item)
    {
        if (string.IsNullOrEmpty(item.useEffect))
            return;

        string[] effects = item.useEffect.Split(';');
        foreach (string effect in effects)
        {
            string[] parts = effect.Split(':');
            if (parts.Length >= 2)
            {
                string effectType = parts[0];
                float value = float.Parse(parts[1]);

                switch (effectType)
                {
                    case "restore_health":
                        // 恢复生命值
                        if (GameManager.Instance != null && GameManager.Instance.playerData != null)
                        {
                            GameManager.Instance.playerData.currentHealth = Mathf.Min(
                                GameManager.Instance.playerData.currentHealth + value,
                                GameManager.Instance.playerData.maxHealth);
                        }
                        break;

                    case "restore_mana":
                        // 恢复魔法值
                        if (GameManager.Instance != null && GameManager.Instance.playerData != null)
                        {
                            GameManager.Instance.playerData.currentMana = Mathf.Min(
                                GameManager.Instance.playerData.currentMana + value,
                                GameManager.Instance.playerData.maxMana);
                        }
                        break;

                    case "buff_attack":
                        // 攻击力增幅
                        if (BuffSystem.Instance != null)
                        {
                            BuffSystem.Instance.ApplyBuff("attack_boost", value, 300f); // 5分钟
                        }
                        break;

                    case "buff_defense":
                        // 防御力增幅
                        if (BuffSystem.Instance != null)
                        {
                            BuffSystem.Instance.ApplyBuff("defense_boost", value, 300f);
                        }
                        break;
                }
            }
        }
    }

    /// <summary>
    /// 获取物品图标
    /// </summary>
    public Sprite GetItemIcon(string itemId)
    {
        ItemData item = GetItemData(itemId);
        if (item != null && !string.IsNullOrEmpty(item.iconPath))
        {
            return Resources.Load<Sprite>(item.iconPath);
        }
        return null;
    }

    /// <summary>
    /// 获取物品稀有度颜色
    /// </summary>
    public Color GetRarityColor(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Common: return Color.white;
            case ItemRarity.Uncommon: return Color.green;
            case ItemRarity.Rare: return Color.blue;
            case ItemRarity.Epic: return new Color(0.6f, 0f, 0.8f); // 紫色
            case ItemRarity.Legendary: return new Color(1f, 0.5f, 0f); // 橙色
            default: return Color.white;
        }
    }
}

/// <summary>
/// 物品数据结构
/// </summary>
[System.Serializable]
public class ItemData
{
    public string id;
    public string name;
    public string description;
    public ItemType type;
    public ItemRarity rarity;
    public int maxStack = 1;
    public string iconPath;
    public string useEffect; // 消耗品效果，如 "restore_health:100"
    public Dictionary<string, float> equipmentStats; // 装备属性，如攻击力、防御力等
}

/// <summary>
/// 物品类型枚举
/// </summary>
public enum ItemType
{
    Consumable,    // 消耗品
    Weapon,        // 武器
    Armor,         // 防具
    Accessory,     // 饰品
    Material,      // 材料
    Quest,         // 任务物品
    Key            // 钥匙物品
}

/// <summary>
/// 物品稀有度枚举
/// </summary>
public enum ItemRarity
{
    Common,        // 普通
    Uncommon,      // 优秀
    Rare,          // 稀有
    Epic,          // 史诗
    Legendary     // 传说
}