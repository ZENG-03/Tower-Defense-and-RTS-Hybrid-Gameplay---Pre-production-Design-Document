using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 重构后的背包系统
/// 展示如何使用新的工具类消除重复代码
/// </summary>
public class RefactoredInventorySystem : PersistentSingleton<RefactoredInventorySystem>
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
        }
        else
        {
            // 初始化默认数据
            InitializeEquipmentSlots();
        }
    }

    /// <summary>
    /// 初始化装备槽
    /// </summary>
    void InitializeEquipmentSlots()
    {
        equippedItems.Clear();
        foreach (EquipmentSlot slot in System.Enum.GetValues(typeof(EquipmentSlot)))
        {
            equippedItems[slot] = null;
        }
    }

    /// <summary>
    /// 添加物品到背包
    /// </summary>
    public bool AddItem(string itemId, int count)
    {
        if (inventoryItems.Count >= maxInventorySlots && !inventoryItems.ContainsKey(itemId))
        {
            Debug.LogWarning("背包已满");
            return false;
        }

        if (inventoryItems.ContainsKey(itemId))
        {
            inventoryItems[itemId].count += count;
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

        // 触发事件
        EventManager.Trigger(GameEvents.ItemAdded, itemId);

        Debug.Log($"添加物品: {itemId} x{count}");
        return true;
    }

    /// <summary>
    /// 从背包移除物品
    /// </summary>
    public bool RemoveItem(string itemId, int count)
    {
        if (!inventoryItems.ContainsKey(itemId))
            return false;

        if (inventoryItems[itemId].count <= count)
        {
            inventoryItems.Remove(itemId);
        }
        else
        {
            inventoryItems[itemId].count -= count;
        }

        // 触发事件
        EventManager.Trigger(GameEvents.ItemRemoved, itemId);

        Debug.Log($"移除物品: {itemId} x{count}");
        return true;
    }

    /// <summary>
    /// 装备物品
    /// </summary>
    public bool EquipItem(string itemId, EquipmentSlot slot)
    {
        if (!inventoryItems.ContainsKey(itemId))
            return false;

        // 卸下当前装备
        if (equippedItems[slot] != null)
        {
            UnequipItem(slot);
        }

        // 装备新物品
        InventoryItem item = inventoryItems[itemId];
        equippedItems[slot] = item;
        inventoryItems.Remove(itemId);

        // 触发事件
        EventManager.Trigger(GameEvents.ItemEquipped, new object[] { slot, item });

        Debug.Log($"装备物品: {itemId} 到 {slot}");
        return true;
    }

    /// <summary>
    /// 卸下装备
    /// </summary>
    public bool UnequipItem(EquipmentSlot slot)
    {
        if (equippedItems[slot] == null)
            return false;

        InventoryItem item = equippedItems[slot];
        equippedItems[slot] = null;

        // 放回背包
        AddItem(item.itemId, item.count);

        // 触发事件
        EventManager.Trigger(GameEvents.ItemUnequipped, new object[] { slot, item });

        Debug.Log($"卸下装备: {slot}");
        return true;
    }

    /// <summary>
    /// 获取背包物品
    /// </summary>
    public Dictionary<string, InventoryItem> GetInventoryItems()
    {
        return new Dictionary<string, InventoryItem>(inventoryItems);
    }

    /// <summary>
    /// 获取装备物品
    /// </summary>
    public Dictionary<EquipmentSlot, InventoryItem> GetEquippedItems()
    {
        return new Dictionary<EquipmentSlot, InventoryItem>(equippedItems);
    }

    // 事件处理方法
    private void OnItemAdded(string itemId)
    {
        if (enableDebugMode)
            Debug.Log($"物品已添加: {itemId}");
    }

    private void OnItemRemoved(string itemId)
    {
        if (enableDebugMode)
            Debug.Log($"物品已移除: {itemId}");
    }

    private void OnItemEquipped(object[] parameters)
    {
        EquipmentSlot slot = (EquipmentSlot)parameters[0];
        InventoryItem item = (InventoryItem)parameters[1];

        if (enableDebugMode)
            Debug.Log($"物品已装备: {item.itemId} 到 {slot}");
    }

    private void OnItemUnequipped(object[] parameters)
    {
        EquipmentSlot slot = (EquipmentSlot)parameters[0];
        InventoryItem item = (InventoryItem)parameters[1];

        if (enableDebugMode)
            Debug.Log($"物品已卸下: {slot}");
    }
}

/// <summary>
/// 背包物品数据结构
/// </summary>
[System.Serializable]
public class InventoryItem
{
    public string itemId;
    public int count;
    public float acquiredTime;
    public Dictionary<string, object> properties;
}

/// <summary>
/// 装备槽枚举
/// </summary>
public enum EquipmentSlot
{
    Head,
    Body,
    Legs,
    Feet,
    Weapon,
    Shield,
    Accessory1,
    Accessory2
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