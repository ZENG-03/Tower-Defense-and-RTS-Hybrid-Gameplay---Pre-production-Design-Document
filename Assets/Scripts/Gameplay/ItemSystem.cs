using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 物品系统
/// 管理游戏中的所有物品、装备和消耗品
/// </summary>
public class ItemSystem : Singleton<ItemSystem>
{
    [Header("物品系统配置")]
    public bool enableDebugMode = false;
    public GameMode currentGameMode = GameMode.StandardBattle;    /// <summary>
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

    // 事件处理方法
    private void OnItemUsed(string itemId)
    {
        // 处理物品使用事件
        if (enableDebugMode)
        {
            ItemData itemData = GetItemData(itemId);
            Debug.Log($"物品使用事件: {itemData?.name ?? itemId}");
        }
    }t maxStackSize = 99;

    // 物品数据库
    private Dictionary<string, ItemData> itemDatabase = new Dictionary<string, ItemData>();

    protected override void OnInitialize()
    {
        base.OnInitialize();

        // 注册事件监听
        EventManager.Subscribe(GameEvents.ItemUsed, OnItemUsed);

        // 初始化物品数据库
        InitializeItemDatabase();

        Debug.Log("物品系统初始化完成");
    }

    protected override void OnCleanup()
    {
        base.OnCleanup();

        // 取消事件监听
        EventManager.Unsubscribe(GameEvents.ItemUsed, OnItemUsed);
    }

    /// <summary>
    /// 设置游戏模式
    /// </summary>
    public void SetGameMode(GameMode mode)
    {
        if (currentGameMode != mode)
        {
            currentGameMode = mode;
            // 重新初始化物品数据库
            itemDatabase.Clear();
            InitializeItemDatabase();
            Debug.Log($"游戏模式已切换为: {mode}");
        }
    }

    /// <summary>
    /// 获取当前游戏模式
    /// </summary>
    public GameMode GetCurrentGameMode()
    {
        return currentGameMode;
    }

    /// <summary>
    /// 初始化物品数据库
    /// </summary>
    void InitializeItemDatabase()
    {
        switch (currentGameMode)
        {
            case GameMode.StandardBattle:
                InitializeStandardBattleItems();
                break;
            case GameMode.WorldExploration:
                InitializeWorldExplorationItems();
                break;
        }

        Debug.Log($"物品数据库初始化完成，共注册 {itemDatabase.Count} 个物品 (模式: {currentGameMode})");
    }

    /// <summary>
    /// 初始化标准对战模式物品（只有金币和科技点）
    /// </summary>
    void InitializeStandardBattleItems()
    {
        // 货币物品 - 标准对战模式的核心物品
        RegisterItem(new ItemData
        {
            id = "gold_coin",
            name = "金币",
            description = "游戏中的基础货币，用于建造防御塔和升级",
            type = ItemType.Currency,
            rarity = ItemRarity.Common,
            maxStack = 999999, // 对战模式下金币上限更高
            iconPath = "Icons/gold_coin"
        });

        RegisterItem(new ItemData
        {
            id = "tech_point",
            name = "科技点",
            description = "用于解锁科技和升级的特殊资源",
            type = ItemType.Currency,
            rarity = ItemRarity.Rare,
            maxStack = 9999,
            iconPath = "Icons/tech_point"
        });
    }

    /// <summary>
    /// 初始化大世界探索模式物品（完整物品系统）
    /// </summary>
    void InitializeWorldExplorationItems()
    {
        // 建筑材料
        RegisterItem(new ItemData
        {
            id = "wood_plank",
            name = "木板",
            description = "基础建筑材料，用于建造防御塔",
            type = ItemType.Material,
            rarity = ItemRarity.Common,
            maxStack = 200,
            iconPath = "Icons/wood_plank"
        });

        RegisterItem(new ItemData
        {
            id = "stone_block",
            name = "石块",
            description = "坚固的建筑材料，用于建造高级防御设施",
            type = ItemType.Material,
            rarity = ItemRarity.Common,
            maxStack = 100,
            iconPath = "Icons/stone_block"
        });

        RegisterItem(new ItemData
        {
            id = "iron_ingot",
            name = "铁锭",
            description = "金属材料，用于锻造武器和高级装备",
            type = ItemType.Material,
            rarity = ItemRarity.Uncommon,
            maxStack = 50,
            iconPath = "Icons/iron_ingot"
        });

        RegisterItem(new ItemData
        {
            id = "magic_crystal",
            name = "魔法水晶",
            description = "蕴含魔力的水晶，用于魔法塔和法术道具",
            type = ItemType.Material,
            rarity = ItemRarity.Rare,
            maxStack = 25,
            iconPath = "Icons/magic_crystal"
        });

        // 防御塔组件
        RegisterItem(new ItemData
        {
            id = "arrow_bundle",
            name = "箭矢束",
            description = "箭塔使用的箭矢，增加箭塔的攻击次数",
            type = ItemType.Consumable,
            rarity = ItemRarity.Common,
            maxStack = 100,
            iconPath = "Icons/arrow_bundle",
            useEffect = "tower_ammo:archer_tower:50"
        });

        RegisterItem(new ItemData
        {
            id = "cannonball",
            name = "炮弹",
            description = "加农炮使用的弹药",
            type = ItemType.Consumable,
            rarity = ItemRarity.Uncommon,
            maxStack = 20,
            iconPath = "Icons/cannonball",
            useEffect = "tower_ammo:cannon_tower:10"
        });

        RegisterItem(new ItemData
        {
            id = "mana_orb",
            name = "魔力宝珠",
            description = "为魔法塔补充魔力",
            type = ItemType.Consumable,
            rarity = ItemRarity.Rare,
            maxStack = 30,
            iconPath = "Icons/mana_orb",
            useEffect = "tower_mana:magic_tower:100"
        });

        // 特殊道具
        RegisterItem(new ItemData
        {
            id = "time_accelerator",
            name = "时间加速器",
            description = "加速游戏时间5分钟，提高资源获取速度",
            type = ItemType.Consumable,
            rarity = ItemRarity.Epic,
            maxStack = 5,
            iconPath = "Icons/time_accelerator",
            useEffect = "time_boost:300"
        });

        RegisterItem(new ItemData
        {
            id = "lightning_strike",
            name = "闪电打击",
            description = "召唤闪电打击指定区域的敌人",
            type = ItemType.Consumable,
            rarity = ItemRarity.Epic,
            maxStack = 3,
            iconPath = "Icons/lightning_strike",
            useEffect = "area_damage:lightning:500"
        });

        RegisterItem(new ItemData
        {
            id = "defense_boost",
            name = "防御强化",
            description = "临时提升所有防御塔的防御力",
            type = ItemType.Consumable,
            rarity = ItemRarity.Rare,
            maxStack = 10,
            iconPath = "Icons/defense_boost",
            useEffect = "tower_buff:defense:50:180"
        });

        RegisterItem(new ItemData
        {
            id = "attack_boost",
            name = "攻击强化",
            description = "临时提升所有防御塔的攻击力",
            type = ItemRarity.Rare,
            maxStack = 10,
            iconPath = "Icons/attack_boost",
            useEffect = "tower_buff:attack:30:180"
        });

        // 英雄升级材料
        RegisterItem(new ItemData
        {
            id = "hero_experience_orb",
            name = "英雄经验宝珠",
            description = "为英雄提供经验值",
            type = ItemType.Consumable,
            rarity = ItemRarity.Uncommon,
            maxStack = 50,
            iconPath = "Icons/hero_exp_orb",
            useEffect = "hero_exp:100"
        });

        RegisterItem(new ItemData
        {
            id = "skill_upgrade_crystal",
            name = "技能升级水晶",
            description = "用于升级英雄技能",
            type = ItemType.Material,
            rarity = ItemRarity.Epic,
            maxStack = 10,
            iconPath = "Icons/skill_crystal"
        });

        // 货币物品
        RegisterItem(new ItemData
        {
            id = "gold_coin",
            name = "金币",
            description = "游戏中的基础货币",
            type = ItemType.Currency,
            rarity = ItemRarity.Common,
            maxStack = 999,
            iconPath = "Icons/gold_coin"
        });

        RegisterItem(new ItemData
        {
            id = "gem",
            name = "宝石",
            description = "高级货币，用于购买稀有物品",
            type = ItemType.Currency,
            rarity = ItemRarity.Rare,
            maxStack = 100,
            iconPath = "Icons/gem"
        });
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

        EventManager.Trigger(GameEvents.ItemUsed, itemId);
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

                switch (effectType)
                {
                    case "tower_ammo":
                        // 为指定类型的塔补充弹药
                        if (parts.Length >= 3)
                        {
                            string towerType = parts[1];
                            int ammoAmount = int.Parse(parts[2]);
                            AddTowerAmmo(towerType, ammoAmount);
                        }
                        break;

                    case "tower_mana":
                        // 为魔法塔补充魔力
                        if (parts.Length >= 3)
                        {
                            string towerType = parts[1];
                            int manaAmount = int.Parse(parts[2]);
                            AddTowerMana(towerType, manaAmount);
                        }
                        break;

                    case "time_boost":
                        // 时间加速
                        float duration = float.Parse(parts[1]);
                        ActivateTimeBoost(duration);
                        break;

                    case "area_damage":
                        // 区域伤害
                        if (parts.Length >= 3)
                        {
                            string damageType = parts[1];
                            int damage = int.Parse(parts[2]);
                            TriggerAreaDamage(damageType, damage);
                        }
                        break;

                    case "tower_buff":
                        // 塔增幅
                        if (parts.Length >= 4)
                        {
                            string buffType = parts[1];
                            float buffValue = float.Parse(parts[2]);
                            float buffDuration = float.Parse(parts[3]);
                            ApplyTowerBuff(buffType, buffValue, buffDuration);
                        }
                        break;

                    case "hero_exp":
                        // 英雄经验
                        int expAmount = int.Parse(parts[1]);
                        GrantHeroExperience(expAmount);
                        break;
                }
            }
        }
    }

    /// <summary>
    /// 为指定类型的塔补充弹药
    /// </summary>
    private void AddTowerAmmo(string towerType, int amount)
    {
        // 触发塔弹药补充事件
        EventManager.Trigger(GameEvents.TowerAmmoAdded, towerType, amount);
        if (enableDebugMode)
            Debug.Log($"为{towerType}塔补充了{amount}发弹药");
    }

    /// <summary>
    /// 为魔法塔补充魔力
    /// </summary>
    private void AddTowerMana(string towerType, int amount)
    {
        // 触发塔魔力补充事件
        EventManager.Trigger(GameEvents.TowerManaAdded, towerType, amount);
        if (enableDebugMode)
            Debug.Log($"为{towerType}塔补充了{amount}点魔力");
    }

    /// <summary>
    /// 激活时间加速
    /// </summary>
    private void ActivateTimeBoost(float duration)
    {
        // 触发时间加速事件
        EventManager.Trigger(GameEvents.TimeBoostActivated, duration);
        if (enableDebugMode)
            Debug.Log($"激活时间加速，持续{duration}秒");
    }

    /// <summary>
    /// 触发区域伤害
    /// </summary>
    private void TriggerAreaDamage(string damageType, int damage)
    {
        // 触发区域伤害事件
        EventManager.Trigger(GameEvents.AreaDamageTriggered, damageType, damage);
        if (enableDebugMode)
            Debug.Log($"触发{damageType}区域伤害，伤害值{damage}");
    }

    /// <summary>
    /// 应用塔增幅
    /// </summary>
    private void ApplyTowerBuff(string buffType, float buffValue, float duration)
    {
        // 触发塔增幅事件
        EventManager.Trigger(GameEvents.TowerBuffApplied, buffType, buffValue, duration);
        if (enableDebugMode)
            Debug.Log($"应用{buffType}增幅，值{buffValue}，持续{duration}秒");
    }

    /// <summary>
    /// 授予英雄经验
    /// </summary>
    private void GrantHeroExperience(int amount)
    {
        // 触发英雄经验获得事件
        EventManager.Trigger(GameEvents.HeroExperienceGained, amount);
        if (enableDebugMode)
            Debug.Log($"英雄获得{amount}点经验");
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
    public string useEffect; // 消耗品效果，如 "tower_ammo:archer_tower:50"
}

/// <summary>
/// 物品类型枚举
/// </summary>
public enum ItemType
{
    Consumable,    // 消耗品（如弹药、道具）
    Material,      // 材料（如建筑材料、升级材料）
    Currency,      // 货币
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

/// <summary>
/// 游戏模式枚举
/// </summary>
public enum GameMode
{
    StandardBattle,    // 标准对战模式（只有金币和科技点）
    WorldExploration   // 大世界探索模式（完整物品系统）
}