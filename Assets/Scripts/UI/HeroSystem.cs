using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 英雄系统
/// 管理英雄的创建、成长、技能和装备
/// </summary>
public class HeroSystem : MonoBehaviour
{
    [Header("英雄系统配置")]
    public bool enableHeroSystem = true;
    public bool enableDebugMode = false;
    public float heroUpdateInterval = 1f; // 英雄更新间隔（秒）

    [Header("英雄成长配置")]
    public int maxHeroLevel = 100;
    public float baseExpMultiplier = 1.2f;
    public int expPerLevelBase = 100;

    [Header("技能配置")]
    public int maxActiveSkills = 4;
    public int maxPassiveSkills = 6;
    public float skillCooldownReduction = 0.1f;

    // 单例模式
    private static HeroSystem _instance;
    public static HeroSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<HeroSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("HeroSystem");
                    _instance = go.AddComponent<HeroSystem>();
                }
            }
            return _instance;
        }
    }

    // 英雄数据
    private List<Hero> heroes = new List<Hero>();
    private Dictionary<HeroType, HeroTemplate> heroTemplates = new Dictionary<HeroType, HeroTemplate>();
    private List<HeroSkill> availableSkills = new List<HeroSkill>();
    private List<HeroEquipment> availableEquipment = new List<HeroEquipment>();

    // 英雄统计
    private HeroStatistics heroStats = new HeroStatistics();

    // 事件系统
    public static System.Action<Hero> OnHeroCreated;
    public static System.Action<Hero, int> OnHeroLeveledUp;
    public static System.Action<Hero, HeroSkill> OnSkillLearned;
    public static System.Action<Hero, HeroEquipment> OnEquipmentEquipped;
    public static System.Action<Hero> OnHeroPromoted;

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

        InitializeHeroSystem();
    }

    void Start()
    {
        LoadHeroData();
        StartHeroUpdates();
    }

    void Update()
    {
        if (enableHeroSystem)
        {
            UpdateHeroes();
        }
    }

    /// <summary>
    /// 初始化英雄系统
    /// </summary>
    void InitializeHeroSystem()
    {
        // 初始化英雄模板
        InitializeHeroTemplates();

        // 初始化技能库
        InitializeSkillLibrary();

        // 初始化装备库
        InitializeEquipmentLibrary();
    }

    /// <summary>
    /// 初始化英雄模板
    /// </summary>
    void InitializeHeroTemplates()
    {
        // 攻击型英雄
        heroTemplates[HeroType.Attack] = new HeroTemplate
        {
            type = HeroType.Attack,
            name = "攻击英雄",
            description = "专注于输出伤害的近战英雄",
            baseStats = new HeroStats { attack = 100, defense = 50, health = 800, speed = 80 },
            growthStats = new HeroStats { attack = 8, defense = 3, health = 60, speed = 4 },
            primaryAttribute = HeroAttribute.Attack,
            recommendedSkills = new List<HeroSkillType> { HeroSkillType.MeleeAttack, HeroSkillType.Berserk, HeroSkillType.CriticalStrike }
        };

        // 防御型英雄
        heroTemplates[HeroType.Defense] = new HeroTemplate
        {
            type = HeroType.Defense,
            name = "防御英雄",
            description = "擅长保护队友和承受伤害的坦克英雄",
            baseStats = new HeroStats { attack = 60, defense = 120, health = 1200, speed = 60 },
            growthStats = new HeroStats { attack = 4, defense = 9, health = 90, speed = 3 },
            primaryAttribute = HeroAttribute.Defense,
            recommendedSkills = new List<HeroSkillType> { HeroSkillType.ShieldWall, HeroSkillType.Taunt, HeroSkillType.Regeneration }
        };

        // 辅助型英雄
        heroTemplates[HeroType.Support] = new HeroTemplate
        {
            type = HeroType.Support,
            name = "辅助英雄",
            description = "提供治疗和增益效果的支援英雄",
            baseStats = new HeroStats { attack = 40, defense = 40, health = 600, speed = 70 },
            growthStats = new HeroStats { attack = 3, defense = 3, health = 45, speed = 5 },
            primaryAttribute = HeroAttribute.Support,
            recommendedSkills = new List<HeroSkillType> { HeroSkillType.Heal, HeroSkillType.Buff, HeroSkillType.Resurrection }
        };

        // 经济型英雄
        heroTemplates[HeroType.Economy] = new HeroTemplate
        {
            type = HeroType.Economy,
            name = "经济英雄",
            description = "专注于资源获取和经济发展的英雄",
            baseStats = new HeroStats { attack = 50, defense = 60, health = 700, speed = 75 },
            growthStats = new HeroStats { attack = 4, defense = 4, health = 50, speed = 5 },
            primaryAttribute = HeroAttribute.Economy,
            recommendedSkills = new List<HeroSkillType> { HeroSkillType.ResourceBoost, HeroSkillType.EconomyAura, HeroSkillType.Trade }
        };
    }

    /// <summary>
    /// 初始化技能库
    /// </summary>
    void InitializeSkillLibrary()
    {
        // 近战攻击
        availableSkills.Add(new HeroSkill
        {
            type = HeroSkillType.MeleeAttack,
            name = "近战攻击",
            description = "对附近敌人造成物理伤害",
            skillType = SkillType.Active,
            cooldown = 1f,
            manaCost = 0,
            damage = 100,
            range = 2f
        });

        // 狂暴
        availableSkills.Add(new HeroSkill
        {
            type = HeroSkillType.Berserk,
            name = "狂暴",
            description = "增加攻击速度和移动速度，但降低防御",
            skillType = SkillType.Active,
            cooldown = 30f,
            manaCost = 50,
            duration = 10f,
            effects = new List<SkillEffect>
            {
                new SkillEffect { type = EffectType.AttackSpeed, value = 0.5f },
                new SkillEffect { type = EffectType.MoveSpeed, value = 0.3f },
                new SkillEffect { type = EffectType.Defense, value = -0.2f }
            }
        });

        // 盾墙
        availableSkills.Add(new HeroSkill
        {
            type = HeroSkillType.ShieldWall,
            name = "盾墙",
            description = "大幅提升防御力，减少受到的伤害",
            skillType = SkillType.Active,
            cooldown = 45f,
            manaCost = 60,
            duration = 8f,
            effects = new List<SkillEffect>
            {
                new SkillEffect { type = EffectType.Defense, value = 1.0f },
                new SkillEffect { type = EffectType.DamageReduction, value = 0.5f }
            }
        });

        // 治疗
        availableSkills.Add(new HeroSkill
        {
            type = HeroSkillType.Heal,
            name = "治疗",
            description = "恢复目标生命值",
            skillType = SkillType.Active,
            cooldown = 15f,
            manaCost = 40,
            healAmount = 200,
            range = 10f
        });

        // 资源增幅
        availableSkills.Add(new HeroSkill
        {
            type = HeroSkillType.ResourceBoost,
            name = "资源增幅",
            description = "增加周围单位的资源获取效率",
            skillType = SkillType.Passive,
            range = 15f,
            effects = new List<SkillEffect>
            {
                new SkillEffect { type = EffectType.ResourceMultiplier, value = 0.25f }
            }
        });
    }

    /// <summary>
    /// 初始化装备库
    /// </summary>
    void InitializeEquipmentLibrary()
    {
        // 武器
        availableEquipment.Add(new HeroEquipment
        {
            type = EquipmentType.Weapon,
            name = "铁剑",
            description = "普通的铁制剑",
            rarity = EquipmentRarity.Common,
            stats = new HeroStats { attack = 20 },
            requiredLevel = 1
        });

        availableEquipment.Add(new HeroEquipment
        {
            type = EquipmentType.Weapon,
            name = "钢剑",
            description = "锋利的钢制剑",
            rarity = EquipmentRarity.Uncommon,
            stats = new HeroStats { attack = 35 },
            requiredLevel = 5
        });

        // 护甲
        availableEquipment.Add(new HeroEquipment
        {
            type = EquipmentType.Armor,
            name = "皮甲",
            description = "轻便的皮革护甲",
            rarity = EquipmentRarity.Common,
            stats = new HeroStats { defense = 15 },
            requiredLevel = 1
        });

        availableEquipment.Add(new HeroEquipment
        {
            type = EquipmentType.Armor,
            name = "锁子甲",
            description = "坚固的链甲护甲",
            rarity = EquipmentRarity.Uncommon,
            stats = new HeroStats { defense = 25 },
            requiredLevel = 5
        });

        // 饰品
        availableEquipment.Add(new HeroEquipment
        {
            type = EquipmentType.Accessory,
            name = "力量戒指",
            description = "增加力量的魔法戒指",
            rarity = EquipmentRarity.Rare,
            stats = new HeroStats { attack = 15, health = 50 },
            requiredLevel = 10
        });
    }

    /// <summary>
    /// 创建新英雄
    /// </summary>
    public Hero CreateHero(HeroType type, string customName = null)
    {
        if (!heroTemplates.ContainsKey(type))
        {
            Debug.LogError($"HeroSystem: 未知的英雄类型 {type}");
            return null;
        }

        HeroTemplate template = heroTemplates[type];
        Hero newHero = new Hero
        {
            id = GenerateHeroId(),
            type = type,
            name = customName ?? template.name,
            level = 1,
            experience = 0,
            template = template,
            currentStats = new HeroStats(template.baseStats),
            equipment = new Dictionary<EquipmentType, HeroEquipment>(),
            skills = new List<HeroSkill>(),
            isActive = true
        };

        heroes.Add(newHero);
        OnHeroCreated?.Invoke(newHero);

        if (enableDebugMode)
        {
            Debug.Log($"HeroSystem: 创建英雄 {newHero.name} (ID: {newHero.id})");
        }

        return newHero;
    }

    /// <summary>
    /// 英雄升级
    /// </summary>
    public bool LevelUpHero(int heroId)
    {
        Hero hero = heroes.Find(h => h.id == heroId);
        if (hero == null || hero.level >= maxHeroLevel)
        {
            return false;
        }

        int expRequired = CalculateExpRequired(hero.level);
        if (hero.experience < expRequired)
        {
            return false;
        }

        hero.experience -= expRequired;
        hero.level++;

        // 应用成长属性
        hero.currentStats.attack += hero.template.growthStats.attack;
        hero.currentStats.defense += hero.template.growthStats.defense;
        hero.currentStats.health += hero.template.growthStats.health;
        hero.currentStats.speed += hero.template.growthStats.speed;

        OnHeroLeveledUp?.Invoke(hero, hero.level);

        if (enableDebugMode)
        {
            Debug.Log($"HeroSystem: 英雄 {hero.name} 升级到 {hero.level} 级");
        }

        return true;
    }

    /// <summary>
    /// 学习技能
    /// </summary>
    public bool LearnSkill(int heroId, HeroSkillType skillType)
    {
        Hero hero = heroes.Find(h => h.id == heroId);
        if (hero == null)
        {
            return false;
        }

        HeroSkill skill = availableSkills.Find(s => s.type == skillType);
        if (skill == null || hero.skills.Contains(skill))
        {
            return false;
        }

        // 检查技能槽位限制
        int activeSkillCount = hero.skills.Count(s => s.skillType == SkillType.Active);
        int passiveSkillCount = hero.skills.Count(s => s.skillType == SkillType.Passive);

        if ((skill.skillType == SkillType.Active && activeSkillCount >= maxActiveSkills) ||
            (skill.skillType == SkillType.Passive && passiveSkillCount >= maxPassiveSkills))
        {
            return false;
        }

        hero.skills.Add(skill);
        OnSkillLearned?.Invoke(hero, skill);

        if (enableDebugMode)
        {
            Debug.Log($"HeroSystem: 英雄 {hero.name} 学习技能 {skill.name}");
        }

        return true;
    }

    /// <summary>
    /// 装备物品
    /// </summary>
    public bool EquipItem(int heroId, int equipmentId)
    {
        Hero hero = heroes.Find(h => h.id == heroId);
        HeroEquipment equipment = availableEquipment.Find(e => e.id == equipmentId);

        if (hero == null || equipment == null || hero.level < equipment.requiredLevel)
        {
            return false;
        }

        // 移除旧装备
        if (hero.equipment.ContainsKey(equipment.type))
        {
            UnequipItem(heroId, equipment.type);
        }

        // 装备新物品
        hero.equipment[equipment.type] = equipment;

        // 应用装备属性
        hero.currentStats.attack += equipment.stats.attack;
        hero.currentStats.defense += equipment.stats.defense;
        hero.currentStats.health += equipment.stats.health;
        hero.currentStats.speed += equipment.stats.speed;

        OnEquipmentEquipped?.Invoke(hero, equipment);

        if (enableDebugMode)
        {
            Debug.Log($"HeroSystem: 英雄 {hero.name} 装备 {equipment.name}");
        }

        return true;
    }

    /// <summary>
    /// 卸下装备
    /// </summary>
    public bool UnequipItem(int heroId, EquipmentType equipmentType)
    {
        Hero hero = heroes.Find(h => h.id == heroId);
        if (hero == null || !hero.equipment.ContainsKey(equipmentType))
        {
            return false;
        }

        HeroEquipment equipment = hero.equipment[equipmentType];
        hero.equipment.Remove(equipmentType);

        // 移除装备属性
        hero.currentStats.attack -= equipment.stats.attack;
        hero.currentStats.defense -= equipment.stats.defense;
        hero.currentStats.health -= equipment.stats.health;
        hero.currentStats.speed -= equipment.stats.speed;

        return true;
    }

    /// <summary>
    /// 获得经验值
    /// </summary>
    public void GainExperience(int heroId, int expAmount)
    {
        Hero hero = heroes.Find(h => h.id == heroId);
        if (hero == null || hero.level >= maxHeroLevel)
        {
            return;
        }

        hero.experience += expAmount;

        // 检查是否可以升级
        while (hero.experience >= CalculateExpRequired(hero.level) && hero.level < maxHeroLevel)
        {
            LevelUpHero(heroId);
        }
    }

    /// <summary>
    /// 计算升级所需经验
    /// </summary>
    private int CalculateExpRequired(int level)
    {
        return (int)(expPerLevelBase * Mathf.Pow(baseExpMultiplier, level - 1));
    }

    /// <summary>
    /// 生成英雄ID
    /// </summary>
    private int GenerateHeroId()
    {
        return heroes.Count > 0 ? heroes.Max(h => h.id) + 1 : 1;
    }

    /// <summary>
    /// 更新英雄状态
    /// </summary>
    private void UpdateHeroes()
    {
        foreach (Hero hero in heroes)
        {
            if (hero.isActive)
            {
                // 更新技能冷却
                foreach (HeroSkill skill in hero.skills)
                {
                    if (skill.currentCooldown > 0)
                    {
                        skill.currentCooldown -= Time.deltaTime;
                    }
                }

                // 更新被动技能效果
                UpdatePassiveSkills(hero);
            }
        }
    }

    /// <summary>
    /// 更新被动技能效果
    /// </summary>
    private void UpdatePassiveSkills(Hero hero)
    {
        foreach (HeroSkill skill in hero.skills.Where(s => s.skillType == SkillType.Passive))
        {
            // 应用被动效果
            foreach (SkillEffect effect in skill.effects)
            {
                ApplySkillEffect(hero, effect);
            }
        }
    }

    /// <summary>
    /// 应用技能效果
    /// </summary>
    private void ApplySkillEffect(Hero hero, SkillEffect effect)
    {
        switch (effect.type)
        {
            case EffectType.AttackSpeed:
                // 增加攻击速度
                break;
            case EffectType.MoveSpeed:
                // 增加移动速度
                break;
            case EffectType.Defense:
                // 增加防御
                break;
            case EffectType.ResourceMultiplier:
                // 增加资源获取倍率
                break;
        }
    }

    /// <summary>
    /// 获取英雄
    /// </summary>
    public Hero GetHero(int heroId)
    {
        return heroes.Find(h => h.id == heroId);
    }

    /// <summary>
    /// 获取所有英雄
    /// </summary>
    public List<Hero> GetAllHeroes()
    {
        return new List<Hero>(heroes);
    }

    /// <summary>
    /// 获取可用技能
    /// </summary>
    public List<HeroSkill> GetAvailableSkills()
    {
        return new List<HeroSkill>(availableSkills);
    }

    /// <summary>
    /// 获取可用装备
    /// </summary>
    public List<HeroEquipment> GetAvailableEquipment()
    {
        return new List<HeroEquipment>(availableEquipment);
    }

    /// <summary>
    /// 加载英雄数据
    /// </summary>
    private void LoadHeroData()
    {
        // 从PlayerPrefs或文件加载英雄数据
        // 这里是简化实现
    }

    /// <summary>
    /// 保存英雄数据
    /// </summary>
    private void SaveHeroData()
    {
        // 保存英雄数据到PlayerPrefs或文件
        // 这里是简化实现
    }

    /// <summary>
    /// 开始英雄更新
    /// </summary>
    private void StartHeroUpdates()
    {
        InvokeRepeating("UpdateHeroes", 0f, heroUpdateInterval);
    }
}

// 英雄相关数据结构
[System.Serializable]
public class Hero
{
    public int id;
    public HeroType type;
    public string name;
    public int level;
    public int experience;
    public HeroTemplate template;
    public HeroStats currentStats;
    public Dictionary<EquipmentType, HeroEquipment> equipment;
    public List<HeroSkill> skills;
    public bool isActive;
}

[System.Serializable]
public class HeroTemplate
{
    public HeroType type;
    public string name;
    public string description;
    public HeroStats baseStats;
    public HeroStats growthStats;
    public HeroAttribute primaryAttribute;
    public List<HeroSkillType> recommendedSkills;
}

[System.Serializable]
public class HeroStats
{
    public float attack;
    public float defense;
    public float health;
    public float speed;

    public HeroStats() { }

    public HeroStats(HeroStats other)
    {
        attack = other.attack;
        defense = other.defense;
        health = other.health;
        speed = other.speed;
    }
}

[System.Serializable]
public class HeroSkill
{
    public HeroSkillType type;
    public string name;
    public string description;
    public SkillType skillType;
    public float cooldown;
    public float currentCooldown;
    public int manaCost;
    public float damage;
    public float healAmount;
    public float range;
    public float duration;
    public List<SkillEffect> effects;
}

[System.Serializable]
public class SkillEffect
{
    public EffectType type;
    public float value;
}

[System.Serializable]
public class HeroEquipment
{
    public int id;
    public EquipmentType type;
    public string name;
    public string description;
    public EquipmentRarity rarity;
    public HeroStats stats;
    public int requiredLevel;
}

[System.Serializable]
public class HeroStatistics
{
    public int totalHeroesCreated;
    public int totalLevelsGained;
    public int totalSkillsLearned;
    public int totalEquipmentEquipped;
}

// 枚举定义
public enum HeroType
{
    Attack,
    Defense,
    Support,
    Economy
}

public enum HeroAttribute
{
    Attack,
    Defense,
    Support,
    Economy
}

public enum HeroSkillType
{
    MeleeAttack,
    Berserk,
    CriticalStrike,
    ShieldWall,
    Taunt,
    Regeneration,
    Heal,
    Buff,
    Resurrection,
    ResourceBoost,
    EconomyAura,
    Trade
}

public enum SkillType
{
    Active,
    Passive
}

public enum EffectType
{
    AttackSpeed,
    MoveSpeed,
    Defense,
    DamageReduction,
    ResourceMultiplier
}

public enum EquipmentType
{
    Weapon,
    Armor,
    Accessory
}

public enum EquipmentRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}</content>
<parameter name="filePath">c:\Users\12632\塔防与RTS融合玩法前期设计文档（未开发）\Assets\Scripts\UI\HeroSystem.cs