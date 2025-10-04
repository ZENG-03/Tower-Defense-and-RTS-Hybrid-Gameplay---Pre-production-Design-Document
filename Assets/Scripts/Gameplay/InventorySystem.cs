using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 背包系统
/// 管理玩家的物品背包、装备栏和仓库
/// </summary>
public class InventorySystem : PersistentSingleton<InventorySystem>
{
    [Header("背包系统配置")]
    public bool enableDebugMode = false;
    public int maxInventorySlots = 50;
    public int maxEquipmentSlots = 8;

    // 背包数据
    private Dictionary<string, InventoryItem> inventoryItems = new Dictionary<string, InventoryItem>();
    private Dictionary<EquipmentSlot, InventoryItem> equippedItems = new Dictionary<EquipmentSlot, InventoryItem>();

    protected override void OnInitialize()
    {
        base.OnInitialize();

        // 注册事件监听
        EventManager.Subscribe(GameEvents.ItemAdded, OnItemAdded);
        EventManager.Subscribe(GameEvents.ItemRemoved, OnItemRemoved);
        EventManager.Subscribe(GameEvents.ItemEquipped, OnItemEquipped);
        EventManager.Subscribe(GameEvents.ItemUnequipped, OnItemUnequipped);

        // 初始化装备槽
        InitializeEquipmentSlots();

        Debug.Log("背包系统初始化完成");
    }

    protected override void OnCleanup()
    {
        base.OnCleanup();

        // 取消事件监听
        EventManager.Unsubscribe(GameEvents.ItemAdded, OnItemAdded);
        EventManager.Unsubscribe(GameEvents.ItemRemoved, OnItemRemoved);
        EventManager.Unsubscribe(GameEvents.ItemEquipped, OnItemEquipped);
        EventManager.Unsubscribe(GameEvents.ItemUnequipped, OnItemUnequipped);
    }

    protected override void SaveData()
    {
        // 使用DataManager保存数据
        InventorySaveData saveData = new InventorySaveData
        {
            inventoryItems = new List<InventoryItem>(this.inventoryItems.Values),
            equippedItems = new Dictionary<EquipmentSlot, InventoryItem>(this.equippedItems)
        };

        DataManager.Instance.Save(DataKeys.Inventory, saveData);
    }

    protected override void LoadData()
    {
        // 使用DataManager加载数据
        InventorySaveData saveData = DataManager.Instance.Load<InventorySaveData>(DataKeys.Inventory);
        if (saveData != null)
        {
            inventoryItems.Clear();
            foreach (InventoryItem item in saveData.inventoryItems)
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
        else
        {
            // 初始化默认数据
            InitializeEquipmentSlots();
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

        EventManager.Trigger(GameEvents.ItemAdded, itemId, count);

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

            EventManager.Trigger(GameEvents.ItemRemoved, itemId, count);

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
        EventManager.Trigger(GameEvents.ItemEquipped, slot, equippedItem);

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
        EventManager.Trigger(GameEvents.ItemUnequipped, slot, equippedItem);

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
    /// 初始化装备槽
    /// </summary>
    private void InitializeEquipmentSlots()
    {
        // 初始化装备槽位
        equippedItems = new Dictionary<EquipmentSlot, InventoryItem>();
    }

    // 事件处理方法
    private void OnItemAdded(string itemId, int count)
    {
        // 处理物品添加事件
        if (enableDebugMode)
        {
            ItemData itemData = ItemSystem.Instance?.GetItemData(itemId);
            Debug.Log($"物品添加事件: {itemData?.name ?? itemId} x{count}");
        }
    }

    private void OnItemRemoved(string itemId, int count)
    {
        // 处理物品移除事件
        if (enableDebugMode)
        {
            ItemData itemData = ItemSystem.Instance?.GetItemData(itemId);
            Debug.Log($"物品移除事件: {itemData?.name ?? itemId} x{count}");
        }
    }

    private void OnItemEquipped(EquipmentSlot slot, InventoryItem item)
    {
        // 处理物品装备事件
        if (enableDebugMode)
        {
            ItemData itemData = ItemSystem.Instance?.GetItemData(item.itemId);
            Debug.Log($"物品装备事件: {itemData?.name ?? item.itemId} 到 {slot}");
        }
    }

    private void OnItemUnequipped(EquipmentSlot slot, InventoryItem item)
    {
        // 处理物品卸下事件
        if (enableDebugMode)
        {
            ItemData itemData = ItemSystem.Instance?.GetItemData(item.itemId);
            Debug.Log($"物品卸下事件: {itemData?.name ?? item.itemId} 从 {slot}");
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