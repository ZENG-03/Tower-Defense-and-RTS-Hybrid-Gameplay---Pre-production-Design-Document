using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 重构后的物品系统示例
/// 展示如何使用新的工具类消除重复代码
/// </summary>
public class RefactoredItemSystem : PersistentSingleton<RefactoredItemSystem>
{
    [Header("物品系统配置")]
    public bool enableDebugMode = false;
    public int maxStackSize = 99;

    // 物品数据库
    private Dictionary<string, ItemData> itemDatabase = new Dictionary<string, ItemData>();

    protected override void OnInitialize()
    {
        base.OnInitialize();
        InitializeItemDatabase();

        // 注册事件监听
        EventManager.Subscribe(GameEvents.ItemAdded, OnItemAdded);
        EventManager.Subscribe(GameEvents.ItemRemoved, OnItemRemoved);
        EventManager.Subscribe(GameEvents.ItemUsed, OnItemUsed);
    }

    protected override void OnCleanup()
    {
        base.OnCleanup();

        // 取消事件监听
        EventManager.Unsubscribe(GameEvents.ItemAdded, OnItemAdded);
        EventManager.Unsubscribe(GameEvents.ItemRemoved, OnItemRemoved);
        EventManager.Unsubscribe(GameEvents.ItemUsed, OnItemUsed);
    }

    protected override void SaveData()
    {
        // 使用DataManager保存数据
        DataManager.Instance.Save(DataKeys.Inventory, itemDatabase);
    }

    protected override void LoadData()
    {
        // 使用DataManager加载数据
        var loadedData = DataManager.Instance.Load<Dictionary<string, ItemData>>(DataKeys.Inventory);
        if (loadedData != null)
        {
            itemDatabase = loadedData;
        }
        else
        {
            InitializeItemDatabase();
        }
    }

    /// <summary>
    /// 初始化物品数据库
    /// </summary>
    void InitializeItemDatabase()
    {
        // 物品数据初始化逻辑
        itemDatabase.Clear();

        // 示例物品
        AddItemToDatabase("health_potion", new ItemData
        {
            id = "health_potion",
            name = "生命药水",
            description = "恢复生命值",
            type = ItemType.Consumable,
            maxStack = 99
        });

        Debug.Log($"物品数据库初始化完成，共 {itemDatabase.Count} 个物品");
    }

    /// <summary>
    /// 添加物品到数据库
    /// </summary>
    public void AddItemToDatabase(string id, ItemData itemData)
    {
        itemDatabase[id] = itemData;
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
        var itemData = GetItemData(itemId);
        if (itemData == null)
            return false;

        // 使用物品逻辑
        Debug.Log($"使用了物品: {itemData.name} x{count}");

        // 触发事件
        EventManager.Trigger(GameEvents.ItemUsed, itemId);

        return true;
    }

    // 事件处理方法
    private void OnItemAdded(string itemId)
    {
        Debug.Log($"物品已添加: {itemId}");
    }

    private void OnItemRemoved(string itemId)
    {
        Debug.Log($"物品已移除: {itemId}");
    }

    private void OnItemUsed(string itemId)
    {
        Debug.Log($"物品已使用: {itemId}");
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
    public int maxStack;
    public Sprite icon;
    public Dictionary<string, object> properties;
}

/// <summary>
/// 物品类型枚举
/// </summary>
public enum ItemType
{
    Consumable,    // 消耗品
    Equipment,     // 装备
    Material,      // 材料
    Quest          // 任务物品
}