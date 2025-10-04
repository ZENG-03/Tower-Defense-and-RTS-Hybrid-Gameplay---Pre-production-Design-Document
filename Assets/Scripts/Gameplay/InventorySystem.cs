using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 背包系统
/// 管理玩家的物品背包、装备栏和仓库
/// </summary>
public class InventorySystem : MonoBehaviour
{
    [Header("背包系统配置")]
    public bool enableDebugMode = false;
    public int maxInventorySlots = 50;
    public int maxEquipmentSlots = 8;

    // 单例模式
    private static InventorySystem _instance;
    public static InventorySystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<InventorySystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("InventorySystem");
                    _instance = go.AddComponent<InventorySystem>();
                }
            }
            return _instance;
        }
    }

    // 背包数据
    private Dictionary<string, InventoryItem> inventoryItems = new Dictionary<string, InventoryItem>();
    private Dictionary<EquipmentSlot, InventoryItem> equippedItems = new Dictionary<EquipmentSlot, InventoryItem>();

    // 事件系统
    public static System.Action<string, int> OnItemAdded;
    public static System.Action<string, int> OnItemRemoved;
    public static System.Action<EquipmentSlot, InventoryItem> OnItemEquipped;
    public static System.Action<EquipmentSlot, InventoryItem> OnItemUnequipped;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 添加物品到背包
    /// </summary>
    public bool AddItem(string itemId, int count = 1)
    {
        if (count <= 0) return false;

        ItemData itemData = ItemSystem.Instance?.GetItemData(itemId);
        if (itemData == null) return false;

        // 检查背包是否已满
        if (GetTotalItemCount() >= maxInventorySlots && !inventoryItems.ContainsKey(itemId))
        {
            Debug.LogWarning("背包已满，无法添加新物品");
            return false;
        }

        if (inventoryItems.ContainsKey(itemId))
        {
            inventoryItems[itemId].count += count;
            // 限制堆叠数量
            if (inventoryItems[itemId].count > itemData.maxStack)
            {
                inventoryItems[itemId].count = itemData.maxStack;
            }
        }
        else
        {
            inventoryItems[itemId] = new InventoryItem
            {
                itemId = itemId,
                count = count,
                acquiredTime = Time.time
            };
        }

        OnItemAdded?.Invoke(itemId, count);

        if (enableDebugMode)
            Debug.Log($"添加物品: {itemData.name} x{count}");

        return true;
    }

    /// <summary>
    /// 从背包移除物品
    /// </summary>
    public bool RemoveItem(string itemId, int count = 1)
    {
        if (count <= 0 || !inventoryItems.ContainsKey(itemId))
            return false;

        if (inventoryItems[itemId].count >= count)
        {
            inventoryItems[itemId].count -= count;
            if (inventoryItems[itemId].count <= 0)
            {
                inventoryItems.Remove(itemId);
            }

            OnItemRemoved?.Invoke(itemId, count);

            if (enableDebugMode)
            {
                ItemData itemData = ItemSystem.Instance?.GetItemData(itemId);
                Debug.Log($"移除物品: {itemData?.name ?? itemId} x{count}");
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// 检查是否拥有足够物品
    /// </summary>
    public bool HasItem(string itemId, int count = 1)
    {
        return inventoryItems.ContainsKey(itemId) && inventoryItems[itemId].count >= count;
    }

    /// <summary>
    /// 获取物品数量
    /// </summary>
    public int GetItemCount(string itemId)
    {
        return inventoryItems.ContainsKey(itemId) ? inventoryItems[itemId].count : 0;
    }

    /// <summary>
    /// 获取背包物品列表
    /// </summary>
    public Dictionary<string, InventoryItem> GetInventoryItems()
    {
        return new Dictionary<string, InventoryItem>(inventoryItems);
    }

    /// <summary>
    /// 获取总物品数量
    /// </summary>
    public int GetTotalItemCount()
    {
        return inventoryItems.Count;
    }

    /// <summary>
    /// 装备物品
    /// </summary>
    public bool EquipItem(string itemId, EquipmentSlot slot)
    {
        ItemData itemData = ItemSystem.Instance?.GetItemData(itemId);
        if (itemData == null || !CanEquipItem(itemData, slot))
            return false;

        // 如果该槽位已有装备，先卸下
        if (equippedItems.ContainsKey(slot))
        {
            UnequipItem(slot);
        }

        // 从背包移除物品
        if (!RemoveItem(itemId, 1))
            return false;

        // 装备物品
        InventoryItem equippedItem = new InventoryItem
        {
            itemId = itemId,
            count = 1,
            acquiredTime = Time.time
        };

        equippedItems[slot] = equippedItem;
        OnItemEquipped?.Invoke(slot, equippedItem);

        // 应用装备效果
        ApplyEquipmentStats(itemData, true);

        if (enableDebugMode)
            Debug.Log($"装备物品: {itemData.name} 到 {slot}");

        return true;
    }

    /// <summary>
    /// 卸下装备
    /// </summary>
    public bool UnequipItem(EquipmentSlot slot)
    {
        if (!equippedItems.ContainsKey(slot))
            return false;

        InventoryItem equippedItem = equippedItems[slot];
        ItemData itemData = ItemSystem.Instance?.GetItemData(equippedItem.itemId);

        // 移除装备效果
        if (itemData != null)
        {
            ApplyEquipmentStats(itemData, false);
        }

        // 添加回背包
        AddItem(equippedItem.itemId, 1);

        equippedItems.Remove(slot);
        OnItemUnequipped?.Invoke(slot, equippedItem);

        if (enableDebugMode && itemData != null)
            Debug.Log($"卸下装备: {itemData.name} 从 {slot}");

        return true;
    }

    /// <summary>
    /// 获取装备的物品
    /// </summary>
    public InventoryItem GetEquippedItem(EquipmentSlot slot)
    {
        return equippedItems.ContainsKey(slot) ? equippedItems[slot] : null;
    }

    /// <summary>
    /// 获取所有装备的物品
    /// </summary>
    public Dictionary<EquipmentSlot, InventoryItem> GetEquippedItems()
    {
        return new Dictionary<EquipmentSlot, InventoryItem>(equippedItems);
    }

    /// <summary>
    /// 检查物品是否可以装备到指定槽位
    /// </summary>
    private bool CanEquipItem(ItemData itemData, EquipmentSlot slot)
    {
        switch (slot)
        {
            case EquipmentSlot.Weapon:
                return itemData.type == ItemType.Weapon;
            case EquipmentSlot.Armor:
                return itemData.type == ItemType.Armor;
            case EquipmentSlot.Accessory1:
            case EquipmentSlot.Accessory2:
                return itemData.type == ItemType.Accessory;
            default:
                return false;
        }
    }

    /// <summary>
    /// 应用/移除装备属性
    /// </summary>
    private void ApplyEquipmentStats(ItemData itemData, bool apply)
    {
        if (itemData.equipmentStats == null || itemData.equipmentStats.Count == 0)
            return;

        float multiplier = apply ? 1f : -1f;

        foreach (var stat in itemData.equipmentStats)
        {
            switch (stat.Key.ToLower())
            {
                case "attack":
                    // 应用攻击力加成
                    if (HeroSystem.Instance != null)
                    {
                        HeroSystem.Instance.ModifyStat("attack", stat.Value * multiplier);
                    }
                    break;

                case "defense":
                    // 应用防御力加成
                    if (HeroSystem.Instance != null)
                    {
                        HeroSystem.Instance.ModifyStat("defense", stat.Value * multiplier);
                    }
                    break;

                case "health":
                    // 应用生命值加成
                    if (HeroSystem.Instance != null)
                    {
                        HeroSystem.Instance.ModifyStat("maxHealth", stat.Value * multiplier);
                    }
                    break;

                case "speed":
                    // 应用速度加成
                    if (HeroSystem.Instance != null)
                    {
                        HeroSystem.Instance.ModifyStat("speed", stat.Value * multiplier);
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// 保存背包数据
    /// </summary>
    public void SaveInventory()
    {
        if (SaveSystem.Instance != null)
        {
            InventorySaveData saveData = new InventorySaveData
            {
                inventoryItems = new List<InventoryItem>(this.inventoryItems.Values),
                equippedItems = new Dictionary<EquipmentSlot, InventoryItem>(this.equippedItems)
            };

            SaveSystem.Instance.SaveData("inventory", saveData);
        }
    }

    /// <summary>
    /// 加载背包数据
    /// </summary>
    public void LoadInventory()
    {
        if (SaveSystem.Instance != null)
        {
            InventorySaveData saveData = SaveSystem.Instance.LoadData<InventorySaveData>("inventory");
            if (saveData != null)
            {
                inventoryItems.Clear();
                foreach (var item in saveData.inventoryItems)
                {
                    inventoryItems[item.itemId] = item;
                }

                equippedItems = new Dictionary<EquipmentSlot, InventoryItem>(saveData.equippedItems);

                // 重新应用装备效果
                foreach (var equipped in equippedItems)
                {
                    ItemData itemData = ItemSystem.Instance?.GetItemData(equipped.Value.itemId);
                    if (itemData != null)
                    {
                        ApplyEquipmentStats(itemData, true);
                    }
                }
            }
        }
    }
}

/// <summary>
/// 背包物品数据
/// </summary>
[System.Serializable]
public class InventoryItem
{
    public string itemId;
    public int count;
    public float acquiredTime;
}

/// <summary>
/// 装备槽位枚举
/// </summary>
public enum EquipmentSlot
{
    Weapon,        // 主武器
    Armor,         // 防具
    Accessory1,    // 饰品1
    Accessory2     // 饰品2
}

/// <summary>
/// 背包保存数据
/// </summary>
[System.Serializable]
public class InventorySaveData
{
    public List<InventoryItem> inventoryItems;
    public Dictionary<EquipmentSlot, InventoryItem> equippedItems;
}